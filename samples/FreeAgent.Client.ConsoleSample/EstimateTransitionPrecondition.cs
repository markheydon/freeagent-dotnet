using FreeAgent.Client;
using FreeAgent.Client.Samples.Shared.Turpinverse;

namespace FreeAgent.Client.ConsoleSample;

/// <summary>
/// Detects sandbox preconditions that prevent estimate transition console examples from succeeding.
/// </summary>
internal static class EstimateTransitionPrecondition
{
    internal static bool IsSkipFailure(FreeAgentApiException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return TurpinverseEstimateStatusSupport.IsStatusTransitionFailure(exception);
    }
}
