using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

/// <summary>
/// Seeds FreeAgent timeslips from Turpinverse <c>timeslips.json</c> canon.
/// </summary>
public sealed class TurpinverseTimeslipSeeder
{
    public const string CommentPrefix = "turpinverse:";

    private readonly TurpinverseCanonTimeslipCatalog _timeslipCatalog;
    private readonly TurpinverseProjectTaskCatalog _taskCatalog;
    private readonly TurpinverseCompanyDates _companyDates;
    private readonly TurpinverseTaskSeeder _taskSeeder;

    public TurpinverseTimeslipSeeder(
        TurpinverseCanonTimeslipCatalog timeslipCatalog,
        TurpinverseProjectTaskCatalog taskCatalog,
        TurpinverseCompanyDates companyDates,
        TurpinverseTaskSeeder taskSeeder)
    {
        _timeslipCatalog = timeslipCatalog ?? throw new ArgumentNullException(nameof(timeslipCatalog));
        _taskCatalog = taskCatalog ?? throw new ArgumentNullException(nameof(taskCatalog));
        _companyDates = companyDates ?? throw new ArgumentNullException(nameof(companyDates));
        _taskSeeder = taskSeeder ?? throw new ArgumentNullException(nameof(taskSeeder));
    }

    public async Task<TurpinverseTimeslipSeedResult> CreateBlackBessProbeTimeslipAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _timeslipCatalog.EnsureLoadedAsync(forceRefresh: true, cancellationToken).ConfigureAwait(false);
        var canon = _timeslipCatalog.Items.FirstOrDefault(t => t.TimeslipId == "ts-004")
            ?? _timeslipCatalog.Items.First(t => t.ProjectId == TurpinverseProjectCatalog.BlackBessRouteOptimiserProjectId);

        return await UpsertCanonTimeslipAsync(client, canon, cancellationToken);
    }

    public async Task<TurpinverseTimeslipBulkSeedResult> CreateAllTurpinverseTimeslipsAsync(
        FreeAgentClient client,
        bool refreshCanon = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _timeslipCatalog.EnsureLoadedAsync(refreshCanon, cancellationToken).ConfigureAwait(false);
        await _taskCatalog.EnsureLoadedAsync(refreshCanon, cancellationToken).ConfigureAwait(false);
        var projectsByReference = await TurpinverseProjectResolution.LoadProjectsByContractReferenceAsync(client, cancellationToken);
        var minimumDate = await _companyDates.GetMinimumDocumentDateAsync(client, cancellationToken);
        var currentUser = await client.Users.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.TryGetResourceId(out var currentUserId))
        {
            throw new InvalidOperationException("Could not parse the current user ID.");
        }

        var tasksByProjectId = new Dictionary<long, Dictionary<string, ProjectTask>>();

        var created = new List<Timeslip>();
        var updated = new List<Timeslip>();
        var failures = new List<TurpinverseTimeslipSeedFailure>();

        foreach (var canon in _timeslipCatalog.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var result = await UpsertCanonTimeslipAsync(
                    client,
                    canon,
                    cancellationToken,
                    projectsByReference,
                    minimumDate,
                    currentUserId,
                    tasksByProjectId);
                if (result.Action == TimeslipSeedAction.Created)
                {
                    created.Add(result.Timeslip);
                }
                else
                {
                    updated.Add(result.Timeslip);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or FreeAgentApiException)
            {
                failures.Add(new TurpinverseTimeslipSeedFailure(canon.TimeslipId, ex.Message));
            }
        }

        return new TurpinverseTimeslipBulkSeedResult(created, updated, failures);
    }

    public static string BuildComment(string timeslipId) => $"{CommentPrefix}{timeslipId}";

    private async Task<TurpinverseTimeslipSeedResult> UpsertCanonTimeslipAsync(
        FreeAgentClient client,
        TurpinverseCanonTimeslip canon,
        CancellationToken cancellationToken,
        Dictionary<string, Project>? projectsByReference = null,
        DateOnly? minimumDate = null,
        long? currentUserId = null,
        Dictionary<long, Dictionary<string, ProjectTask>>? tasksByProjectId = null)
    {
        var effectiveMinimumDate = minimumDate
            ?? await _companyDates.GetMinimumDocumentDateAsync(client, cancellationToken);
        var datedOn = TurpinverseSalesDateSupport.ClampToMinimum(
            TurpinverseSalesDateSupport.ParseCanonDate(canon.WorkDate, nameof(canon.WorkDate)),
            effectiveMinimumDate);

        projectsByReference ??= await TurpinverseProjectResolution.LoadProjectsByContractReferenceAsync(client, cancellationToken);
        var contractReference = TurpinverseProjectMapper.BuildContractReference(canon.ProjectId);
        if (!projectsByReference.TryGetValue(contractReference, out var project))
        {
            throw new InvalidOperationException($"No FreeAgent project for '{canon.ProjectId}'.");
        }

        var projectId = project.GetResourceId();
        var taskName = TurpinverseTaskSeeder.BuildTaskName(canon.TaskId);
        var projectTasks = await GetOrLoadTurpinverseTasksForProjectAsync(
            client,
            projectId,
            tasksByProjectId,
            cancellationToken);
        if (!projectTasks.TryGetValue(taskName, out var task))
        {
            throw new InvalidOperationException($"No FreeAgent task '{taskName}'. Seed tasks first.");
        }

        if (!task.TryGetResourceId(out var projectTaskId))
        {
            throw new InvalidOperationException($"Could not parse task id for '{taskName}'.");
        }

        long userId;
        if (currentUserId is { } resolvedUserId)
        {
            userId = resolvedUserId;
        }
        else
        {
            var currentUser = await client.Users.GetCurrentUserAsync(cancellationToken);
            if (!currentUser.TryGetResourceId(out userId))
            {
                throw new InvalidOperationException("Could not parse the current user ID.");
            }
        }

        var comment = BuildComment(canon.TimeslipId);
        return await UpsertTimeslipAsync(
            client, task, projectTaskId, projectId, userId, datedOn, canon.Hours, comment, cancellationToken);
    }

    private static async Task<TurpinverseTimeslipSeedResult> UpsertTimeslipAsync(
        FreeAgentClient client,
        ProjectTask task,
        long projectTaskId,
        long projectId,
        long userId,
        DateOnly datedOn,
        decimal hours,
        string comment,
        CancellationToken cancellationToken)
    {
        var existing = await FindExistingTimeslipAsync(client, projectTaskId, userId, datedOn, comment, cancellationToken);
        var desired = new Timeslip
        {
            ProjectTaskId = projectTaskId,
            UserId = userId,
            ProjectId = projectId,
            DatedOn = datedOn,
            Hours = hours,
            Comment = comment
        };

        if (existing is null)
        {
            var created = await client.Timeslips.CreateTimeslipAsync(desired, cancellationToken);
            return new TurpinverseTimeslipSeedResult(created, TimeslipSeedAction.Created);
        }

        desired.Comment = comment;
        var updated = await client.Timeslips.UpdateTimeslipAsync(existing.GetResourceId(), desired, cancellationToken);
        return new TurpinverseTimeslipSeedResult(updated, TimeslipSeedAction.Updated);
    }

    private static async Task<Timeslip?> FindExistingTimeslipAsync(
        FreeAgentClient client,
        long projectTaskId,
        long userId,
        DateOnly datedOn,
        string comment,
        CancellationToken cancellationToken)
    {
        var page = await client.Timeslips.ListAsync(
            userId: userId,
            fromDate: datedOn,
            toDate: datedOn,
            perPage: 100,
            cancellationToken: cancellationToken);

        return page.Items.FirstOrDefault(timeslip =>
            timeslip.ProjectTaskId == projectTaskId
            && string.Equals(timeslip.Comment, comment, StringComparison.Ordinal));
    }

    private static async Task<Dictionary<string, ProjectTask>> GetOrLoadTurpinverseTasksForProjectAsync(
        FreeAgentClient client,
        long projectId,
        Dictionary<long, Dictionary<string, ProjectTask>>? tasksByProjectId,
        CancellationToken cancellationToken)
    {
        if (tasksByProjectId is not null
            && tasksByProjectId.TryGetValue(projectId, out var cached))
        {
            return cached;
        }

        var loaded = await LoadTurpinverseTasksForProjectAsync(client, projectId, cancellationToken);
        tasksByProjectId?[projectId] = loaded;
        return loaded;
    }

    private static async Task<Dictionary<string, ProjectTask>> LoadTurpinverseTasksForProjectAsync(
        FreeAgentClient client,
        long projectId,
        CancellationToken cancellationToken)
    {
        var tasksByName = new Dictionary<string, ProjectTask>(StringComparer.Ordinal);

        await foreach (var task in client.ProjectTasks.ListAutoPagingAsync(projectId: projectId, cancellationToken: cancellationToken))
        {
            if (task.Name?.StartsWith(TurpinverseTaskSeeder.TaskNamePrefix, StringComparison.Ordinal) == true)
            {
                tasksByName[task.Name] = task;
            }
        }

        return tasksByName;
    }
}

public enum TimeslipSeedAction
{
    Created,
    Updated
}

public sealed record TurpinverseTimeslipSeedResult(Timeslip Timeslip, TimeslipSeedAction Action);

public sealed record TurpinverseTimeslipSeedFailure(string TimeslipId, string Message);

public sealed record TurpinverseTimeslipBulkSeedResult(
    IReadOnlyList<Timeslip> Created,
    IReadOnlyList<Timeslip> Updated,
    IReadOnlyList<TurpinverseTimeslipSeedFailure> Failures);
