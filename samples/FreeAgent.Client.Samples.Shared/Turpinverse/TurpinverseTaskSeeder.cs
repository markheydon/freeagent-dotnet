using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

/// <summary>
/// Seeds FreeAgent tasks from Turpinverse <c>project-tasks.json</c> canon.
/// </summary>
public sealed class TurpinverseTaskSeeder
{
    public const string TaskNamePrefix = "turpinverse:";

    private readonly TurpinverseProjectTaskCatalog _taskCatalog;
    private readonly TurpinverseProjectCatalog _projectCatalog;

    public TurpinverseTaskSeeder(
        TurpinverseProjectTaskCatalog taskCatalog,
        TurpinverseProjectCatalog projectCatalog)
    {
        _taskCatalog = taskCatalog ?? throw new ArgumentNullException(nameof(taskCatalog));
        _projectCatalog = projectCatalog ?? throw new ArgumentNullException(nameof(projectCatalog));
    }

    public async Task<TurpinverseTaskSeedResult> CreateBlackBessProbeTaskAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _taskCatalog.EnsureLoadedAsync(forceRefresh: true, cancellationToken).ConfigureAwait(false);
        var canonTask = _taskCatalog.Items.FirstOrDefault(t => t.TaskId == "task-bess-corridor-mapping")
            ?? _taskCatalog.Items.First(t => t.ProjectId == TurpinverseProjectCatalog.BlackBessRouteOptimiserProjectId);

        return await UpsertCanonTaskAsync(client, canonTask, cancellationToken);
    }

    public async Task<TurpinverseTaskBulkSeedResult> CreateAllTurpinverseTasksAsync(
        FreeAgentClient client,
        bool refreshCanon = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _taskCatalog.EnsureLoadedAsync(refreshCanon, cancellationToken).ConfigureAwait(false);
        await _projectCatalog.EnsureLoadedAsync(refreshCanon, cancellationToken).ConfigureAwait(false);

        var created = new List<ProjectTask>();
        var updated = new List<ProjectTask>();
        var failures = new List<TurpinverseTaskSeedFailure>();

        foreach (var canonTask in _taskCatalog.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var result = await UpsertCanonTaskAsync(client, canonTask, cancellationToken);
                if (result.Action == TaskSeedAction.Created)
                {
                    created.Add(result.ProjectTask);
                }
                else
                {
                    updated.Add(result.ProjectTask);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or FreeAgentApiException)
            {
                failures.Add(new TurpinverseTaskSeedFailure(canonTask.ProjectId, canonTask.Name, ex.Message));
            }
        }

        return new TurpinverseTaskBulkSeedResult(created, updated, failures);
    }

    public static string BuildTaskName(string taskId) => $"{TaskNamePrefix}{taskId}";

    private static async Task<TurpinverseTaskSeedResult> UpsertCanonTaskAsync(
        FreeAgentClient client,
        TurpinverseProjectTask canonTask,
        CancellationToken cancellationToken)
    {
        var contractReference = TurpinverseProjectMapper.BuildContractReference(canonTask.ProjectId);
        var project = await ResolveProjectByContractReferenceAsync(client, contractReference, cancellationToken);
        var taskName = BuildTaskName(canonTask.TaskId);
        return await UpsertTaskAsync(client, project, canonTask, taskName, cancellationToken);
    }

    private static async Task<TurpinverseTaskSeedResult> UpsertTaskAsync(
        FreeAgentClient client,
        Project project,
        TurpinverseProjectTask canonTask,
        string taskName,
        CancellationToken cancellationToken)
    {
        var projectId = project.GetResourceId();
        var existingTasks = await LoadTasksByNameForProjectAsync(client, projectId, cancellationToken);
        var desired = new ProjectTask
        {
            Name = taskName,
            IsBillable = canonTask.IsBillable,
            Status = MapStatus(canonTask.Status),
            BillingRate = project.NormalBillingRate ?? 0m,
            BillingPeriod = project.BillingPeriod == ProjectBillingPeriod.Day
                ? ProjectTaskBillingPeriod.Day
                : ProjectTaskBillingPeriod.Hour
        };

        if (!existingTasks.TryGetValue(taskName, out var existingMatch))
        {
            var created = await client.ProjectTasks.CreateProjectTaskAsync(projectId, desired, cancellationToken);
            return new TurpinverseTaskSeedResult(created, TaskSeedAction.Created);
        }

        var taskId = existingMatch.GetResourceId();
        var current = await client.ProjectTasks.GetProjectTaskAsync(taskId, cancellationToken);
        current.Name = desired.Name;
        current.IsBillable = desired.IsBillable;
        current.Status = desired.Status;
        current.BillingRate = desired.BillingRate;
        current.BillingPeriod = desired.BillingPeriod;
        var updated = await client.ProjectTasks.UpdateProjectTaskAsync(taskId, current, cancellationToken);
        return new TurpinverseTaskSeedResult(updated, TaskSeedAction.Updated);
    }

    private static ProjectTaskStatus MapStatus(string status) =>
        status.Equals("Completed", StringComparison.OrdinalIgnoreCase)
            ? ProjectTaskStatus.Completed
            : ProjectTaskStatus.Active;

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

    private static async Task<Dictionary<string, ProjectTask>> LoadTasksByNameForProjectAsync(
        FreeAgentClient client,
        long projectId,
        CancellationToken cancellationToken)
    {
        var tasksByName = new Dictionary<string, ProjectTask>(StringComparer.Ordinal);

        await foreach (var task in client.ProjectTasks.ListAutoPagingAsync(projectId: projectId, cancellationToken: cancellationToken))
        {
            if (task.Name?.StartsWith(TaskNamePrefix, StringComparison.Ordinal) == true)
            {
                tasksByName[task.Name] = task;
            }
        }

        return tasksByName;
    }
}

public enum TaskSeedAction
{
    Created,
    Updated
}

public sealed record TurpinverseTaskSeedResult(ProjectTask ProjectTask, TaskSeedAction Action);

public sealed record TurpinverseTaskSeedFailure(string ProjectId, string Title, string Message);

public sealed record TurpinverseTaskBulkSeedResult(
    IReadOnlyList<ProjectTask> Created,
    IReadOnlyList<ProjectTask> Updated,
    IReadOnlyList<TurpinverseTaskSeedFailure> Failures);
