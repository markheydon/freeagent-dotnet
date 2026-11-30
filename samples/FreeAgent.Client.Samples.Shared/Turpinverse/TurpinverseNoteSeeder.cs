using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

/// <summary>
/// Seeds FreeAgent notes from Turpinverse <c>notes.json</c> accounting canon.
/// </summary>
public sealed class TurpinverseNoteSeeder
{
    public const string NoteContentPrefix = "turpinverse:";

    public const string Note001ContactOrganisationId = "turpin-enterprises";

    private readonly TurpinverseAccountingNoteCatalog _noteCatalog;
    private readonly TurpinverseContactCatalog _contactCatalog;
    private readonly TurpinverseProjectCatalog _projectCatalog;

    public TurpinverseNoteSeeder(
        TurpinverseAccountingNoteCatalog noteCatalog,
        TurpinverseContactCatalog contactCatalog,
        TurpinverseProjectCatalog projectCatalog)
    {
        _noteCatalog = noteCatalog ?? throw new ArgumentNullException(nameof(noteCatalog));
        _contactCatalog = contactCatalog ?? throw new ArgumentNullException(nameof(contactCatalog));
        _projectCatalog = projectCatalog ?? throw new ArgumentNullException(nameof(projectCatalog));
    }

    public async Task<TurpinverseNoteSeedResult> UpsertTurpinEnterprisesContactNoteAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _noteCatalog.EnsureLoadedAsync(forceRefresh: true, cancellationToken).ConfigureAwait(false);
        var note = _noteCatalog.Items.First(n => n.NoteId == "note-001");
        return await UpsertCanonNoteAsync(client, note, cancellationToken);
    }

    public async Task<TurpinverseNoteSeedResult> UpsertBlackBessProjectNoteAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _noteCatalog.EnsureLoadedAsync(forceRefresh: true, cancellationToken).ConfigureAwait(false);
        var note = _noteCatalog.Items.First(n => n.ProjectId == TurpinverseProjectCatalog.BlackBessRouteOptimiserProjectId);
        return await UpsertCanonNoteAsync(client, note, cancellationToken);
    }

    public async Task<TurpinverseNoteBulkSeedResult> CreateAllTurpinverseNotesAsync(
        FreeAgentClient client,
        bool refreshCanon = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _noteCatalog.EnsureLoadedAsync(refreshCanon, cancellationToken).ConfigureAwait(false);
        await _contactCatalog.EnsureLoadedAsync(refreshCanon, cancellationToken).ConfigureAwait(false);
        await _projectCatalog.EnsureLoadedAsync(refreshCanon, cancellationToken).ConfigureAwait(false);

        var created = new List<Note>();
        var updated = new List<Note>();
        var failures = new List<TurpinverseNoteSeedFailure>();

        foreach (var note in _noteCatalog.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var result = await UpsertCanonNoteAsync(client, note, cancellationToken);
                if (result.Action == NoteSeedAction.Created)
                {
                    created.Add(result.Note);
                }
                else
                {
                    updated.Add(result.Note);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or FreeAgentApiException)
            {
                failures.Add(new TurpinverseNoteSeedFailure(note.NoteId, ex.Message));
            }
        }

        return new TurpinverseNoteBulkSeedResult(created, updated, failures);
    }

    public static string BuildNoteContent(TurpinverseCanonNote note) =>
        $"{NoteContentPrefix}{note.NoteId}: {note.Body}";

    private async Task<TurpinverseNoteSeedResult> UpsertCanonNoteAsync(
        FreeAgentClient client,
        TurpinverseCanonNote note,
        CancellationToken cancellationToken)
    {
        var content = BuildNoteContent(note);

        if (!string.IsNullOrWhiteSpace(note.ProjectId))
        {
            var contractReference = TurpinverseProjectMapper.BuildContractReference(note.ProjectId);
            var project = await ResolveProjectByContractReferenceAsync(client, contractReference, cancellationToken);
            return await UpsertProjectNoteAsync(client, project, content, note.NoteId, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(note.ContactId))
        {
            var organisationId = ResolveContactNoteOrganisationId(note);
            var contactId = await TurpinverseOrganisationContactResolution.ResolveContactIdAsync(
                client, _contactCatalog, organisationId, cancellationToken);
            var contact = await client.Contacts.GetContactAsync(contactId, cancellationToken);
            return await UpsertContactNoteAsync(client, contact, content, note.NoteId, cancellationToken);
        }

        throw new InvalidOperationException($"Canon note '{note.NoteId}' has neither projectId nor contactId.");
    }

    internal static string ResolveContactNoteOrganisationId(TurpinverseCanonNote note) =>
        note.NoteId == "note-001"
            ? Note001ContactOrganisationId
            : throw new InvalidOperationException(
                $"Contact note '{note.NoteId}' requires an explicit organisation mapping in the seeder.");

    private static async Task<Project> ResolveProjectByContractReferenceAsync(
        FreeAgentClient client,
        string contractReference,
        CancellationToken cancellationToken)
    {
        var projects = await TurpinverseProjectResolution.LoadProjectsByContractReferenceAsync(client, cancellationToken);
        if (!projects.TryGetValue(contractReference, out var project))
        {
            throw new InvalidOperationException(
                $"No FreeAgent project exists for contract reference '{contractReference}'. Seed projects first.");
        }

        return project;
    }

    private static async Task<TurpinverseNoteSeedResult> UpsertContactNoteAsync(
        FreeAgentClient client,
        Contact contact,
        string content,
        string noteId,
        CancellationToken cancellationToken)
    {
        var contactId = contact.GetResourceId();
        var existing = await client.Notes.ListContactNotesAsync(contactId: contactId, cancellationToken: cancellationToken);
        var match = existing.FirstOrDefault(n => n.Content?.StartsWith($"{NoteContentPrefix}{noteId}:", StringComparison.Ordinal) == true);

        if (match is not null)
        {
            var updated = await client.Notes.UpdateNoteAsync(
                match.GetResourceId(),
                UpdateNoteRequest.Create(content),
                cancellationToken);
            return new TurpinverseNoteSeedResult(updated, NoteSeedAction.Updated);
        }

        var created = await client.Notes.CreateContactNoteAsync(
            contactId,
            CreateContactNoteRequest.Create(content),
            cancellationToken);
        return new TurpinverseNoteSeedResult(created, NoteSeedAction.Created);
    }

    private static async Task<TurpinverseNoteSeedResult> UpsertProjectNoteAsync(
        FreeAgentClient client,
        Project project,
        string content,
        string noteId,
        CancellationToken cancellationToken)
    {
        var projectId = project.GetResourceId();
        var existing = await client.Notes.ListProjectNotesAsync(projectId: projectId, cancellationToken: cancellationToken);
        var match = existing.FirstOrDefault(n => n.Content?.StartsWith($"{NoteContentPrefix}{noteId}:", StringComparison.Ordinal) == true);

        if (match is not null)
        {
            var updated = await client.Notes.UpdateNoteAsync(
                match.GetResourceId(),
                UpdateNoteRequest.Create(content),
                cancellationToken);
            return new TurpinverseNoteSeedResult(updated, NoteSeedAction.Updated);
        }

        var created = await client.Notes.CreateProjectNoteAsync(
            projectId,
            CreateProjectNoteRequest.Create(content),
            cancellationToken);
        return new TurpinverseNoteSeedResult(created, NoteSeedAction.Created);
    }
}

public enum NoteSeedAction
{
    Created,
    Updated
}

public sealed record TurpinverseNoteSeedResult(Note Note, NoteSeedAction Action);

public sealed record TurpinverseNoteSeedFailure(string NoteId, string Message);

public sealed record TurpinverseNoteBulkSeedResult(
    IReadOnlyList<Note> Created,
    IReadOnlyList<Note> Updated,
    IReadOnlyList<TurpinverseNoteSeedFailure> Failures);
