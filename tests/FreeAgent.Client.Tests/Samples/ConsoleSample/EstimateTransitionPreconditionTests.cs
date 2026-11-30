#if NET10_0
using System.Net;
using FreeAgent.Client;
using FreeAgent.Client.ConsoleSample;

namespace FreeAgent.Client.Tests.Samples.ConsoleSample;

public class EstimateTransitionPreconditionTests
{
    [Fact]
    public void IsSkipFailure_ForbiddenEstimateTransition_ReturnsTrue()
    {
        var exception = new FreeAgentApiException(
            "This Estimate cannot be marked as approved",
            "/v2/estimates/1/approve",
            1,
            HttpStatusCode.Forbidden);

        Assert.True(EstimateTransitionPrecondition.IsSkipFailure(exception));
    }

    [Fact]
    public void IsSkipFailure_RebillRequiresProject_ReturnsTrue()
    {
        var exception = new FreeAgentApiException(
            "rebill_type and rebill_factor must be associated with a project",
            "/v2/estimates",
            1,
            HttpStatusCode.UnprocessableEntity);

        Assert.True(EstimateTransitionPrecondition.IsSkipFailure(exception));
    }

    [Fact]
    public void IsSkipFailure_UnrelatedValidation_ReturnsFalse()
    {
        var exception = new FreeAgentApiException(
            "contact is required",
            "/v2/estimates",
            1,
            HttpStatusCode.UnprocessableEntity);

        Assert.False(EstimateTransitionPrecondition.IsSkipFailure(exception));
    }
}

#endif
