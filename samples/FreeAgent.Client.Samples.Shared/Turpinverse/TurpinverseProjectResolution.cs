using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

/// <summary>
/// Resolves Turpinverse project ids to seeded FreeAgent projects.
/// </summary>
internal static class TurpinverseProjectResolution
{
    public static async Task<Dictionary<string, Project>> LoadProjectsByContractReferenceAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken)
    {
        var projectsByReference = new Dictionary<string, Project>(StringComparer.Ordinal);

        await foreach (var project in client.Projects.ListAutoPagingAsync(cancellationToken: cancellationToken))
        {
            if (string.IsNullOrWhiteSpace(project.ContractPoReference)
                || !project.ContractPoReference.StartsWith(TurpinverseProjectMapper.ContractReferencePrefix, StringComparison.Ordinal))
            {
                continue;
            }

            projectsByReference[project.ContractPoReference] = project;
        }

        return projectsByReference;
    }

    public static Dictionary<string, long?> BuildLineProjectIds(
        IEnumerable<string?> turpinverseProjectIds,
        IReadOnlyDictionary<string, Project> projectsByReference)
    {
        var lineProjectIds = new Dictionary<string, long?>(StringComparer.Ordinal);

        foreach (var turpinverseProjectId in turpinverseProjectIds
                     .Where(static id => !string.IsNullOrWhiteSpace(id))
                     .Distinct(StringComparer.Ordinal))
        {
            var contractReference = TurpinverseProjectMapper.BuildContractReference(turpinverseProjectId!);
            if (!projectsByReference.TryGetValue(contractReference, out var project))
            {
                throw new InvalidOperationException(
                    $"No FreeAgent project exists for Turpinverse project '{turpinverseProjectId}'. Seed projects first.");
            }

            lineProjectIds[turpinverseProjectId!] = project.ResourceId;
        }

        return lineProjectIds;
    }

    public static long? ResolveHeaderOrLineProjectId(
        string? headerProjectId,
        IEnumerable<string?> lineProjectIds,
        IReadOnlyDictionary<string, Project> projectsByReference)
    {
        var turpinverseProjectId = !string.IsNullOrWhiteSpace(headerProjectId)
            ? headerProjectId
            : lineProjectIds.FirstOrDefault(static id => !string.IsNullOrWhiteSpace(id));

        if (string.IsNullOrWhiteSpace(turpinverseProjectId))
        {
            return null;
        }

        var contractReference = TurpinverseProjectMapper.BuildContractReference(turpinverseProjectId);
        if (!projectsByReference.TryGetValue(contractReference, out var project))
        {
            throw new InvalidOperationException(
                $"No FreeAgent project exists for Turpinverse project '{turpinverseProjectId}'. Seed projects first.");
        }

        return project.ResourceId;
    }
}
