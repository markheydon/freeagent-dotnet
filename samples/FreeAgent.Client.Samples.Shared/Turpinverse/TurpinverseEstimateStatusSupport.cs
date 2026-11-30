using System.Net;
using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

/// <summary>
/// Normalises Turpinverse quote statuses to FreeAgent estimate transitions.
/// </summary>
internal static class TurpinverseEstimateStatusSupport
{
    /// <summary>
    /// Whether the API rejected a canon status transition (for example sandbox drift or illegal state).
    /// </summary>
    public static bool IsStatusTransitionFailure(FreeAgentApiException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception.StatusCode is not (HttpStatusCode.Forbidden or HttpStatusCode.UnprocessableEntity))
        {
            return false;
        }

        if (exception.Message.Contains("rebill", StringComparison.OrdinalIgnoreCase)
            && exception.Message.Contains("project", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return exception.Message.Contains("estimate", StringComparison.OrdinalIgnoreCase)
            && exception.Message.Contains("cannot be marked", StringComparison.OrdinalIgnoreCase);
    }

    public static bool StatusesEquivalent(EstimateStatus? current, EstimateStatus target) =>
        current == target
        || (target == EstimateStatus.Sent && current is EstimateStatus.Open or EstimateStatus.Sent);

    public static bool RequiresSentState(EstimateStatus target) =>
        target is EstimateStatus.Sent or EstimateStatus.Approved or EstimateStatus.Rejected;
}
