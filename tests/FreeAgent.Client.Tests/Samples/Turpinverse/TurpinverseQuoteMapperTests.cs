#if NET10_0
using System.Net;
using FreeAgent.Client;
using FreeAgent.Client.Samples.Shared.Turpinverse;

namespace FreeAgent.Client.Tests.Samples.Turpinverse;

public class TurpinverseQuoteMapperTests
{
    private static readonly DateOnly MinimumDate = new(2026, 1, 1);

    [Theory]
    [InlineData("Draft", EstimateStatus.Draft)]
    [InlineData("Sent", EstimateStatus.Sent)]
    [InlineData("Accepted", EstimateStatus.Approved)]
    [InlineData("Declined", EstimateStatus.Rejected)]
    [InlineData("Expired", EstimateStatus.Rejected)]
    public void MapStatus_MapsTurpinverseStatuses(string canonStatus, EstimateStatus expected)
    {
        Assert.Equal(expected, TurpinverseQuoteMapper.MapStatus(canonStatus));
    }

    [Fact]
    public void ToFreeAgentEstimate_ClampsHistoricalIssueDateToCompanyMinimum()
    {
        var estimate = TurpinverseQuoteMapper.ToFreeAgentEstimate(
            new TurpinverseQuote
            {
                QuoteId = "quote-005",
                IssueDate = "1737-09-15",
                Currency = "GBP",
                Lines = []
            },
            contactId: 1,
            projectId: null,
            minimumDocumentDate: MinimumDate,
            lineProjectIds: new Dictionary<string, long?>(StringComparer.Ordinal));

        Assert.Equal(MinimumDate, estimate.DatedOn);
    }

    [Theory]
    [InlineData(EstimateStatus.Sent, EstimateStatus.Open, true)]
    [InlineData(EstimateStatus.Sent, EstimateStatus.Sent, true)]
    [InlineData(EstimateStatus.Approved, EstimateStatus.Open, false)]
    public void StatusesEquivalent_TreatsOpenAsSent(EstimateStatus target, EstimateStatus current, bool expected)
    {
        Assert.Equal(expected, TurpinverseEstimateStatusSupport.StatusesEquivalent(current, target));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "This Estimate cannot be marked as approved", true)]
    [InlineData(HttpStatusCode.UnprocessableEntity, "rebill_type must be associated with a project", true)]
    [InlineData(HttpStatusCode.NotFound, "estimate not found", false)]
    public void IsStatusTransitionFailure_DetectsEstimateSeedFailures(HttpStatusCode status, string message, bool expected)
    {
        var exception = new FreeAgentApiException(message, "/v2/estimates/1/approve", 1, status);

        Assert.Equal(expected, TurpinverseEstimateStatusSupport.IsStatusTransitionFailure(exception));
    }

    [Fact]
    public void ToFreeAgentEstimate_SetsHeaderProjectIdFromCanon()
    {
        var estimate = TurpinverseQuoteMapper.ToFreeAgentEstimate(
            new TurpinverseQuote
            {
                QuoteId = "quote-010",
                IssueDate = "2026-03-01",
                Currency = "GBP",
                ProjectId = "palmer-identity-vault",
                Lines = [],
            },
            contactId: 1,
            projectId: 42,
            minimumDocumentDate: MinimumDate,
            lineProjectIds: new Dictionary<string, long?>(StringComparer.Ordinal));

        Assert.Equal(42, estimate.ProjectId);
        Assert.Equal("turpinverse:quote-010", estimate.Reference);
    }
}

#endif
