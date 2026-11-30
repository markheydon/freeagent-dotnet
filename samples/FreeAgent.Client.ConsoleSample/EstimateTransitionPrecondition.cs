using System.Net;
using FreeAgent.Client;

namespace FreeAgent.Client.ConsoleSample;

/// <summary>
/// Detects sandbox preconditions that prevent estimate transition console examples from succeeding.
/// </summary>
internal static class EstimateTransitionPrecondition
{
    internal static bool IsSkipFailure(FreeAgentApiException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception.StatusCode is HttpStatusCode.Forbidden
            && exception.Message.Contains("estimate", StringComparison.OrdinalIgnoreCase)
            && exception.Message.Contains("cannot be marked", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return exception.StatusCode is HttpStatusCode.UnprocessableEntity
            && exception.Message.Contains("rebill", StringComparison.OrdinalIgnoreCase)
            && exception.Message.Contains("project", StringComparison.OrdinalIgnoreCase);
    }
}
