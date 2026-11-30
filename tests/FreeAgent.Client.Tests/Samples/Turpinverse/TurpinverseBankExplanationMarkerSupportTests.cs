#if NET10_0
using FreeAgent.Client.Samples.Shared.Turpinverse;

namespace FreeAgent.Client.Tests.Samples.Turpinverse;

public class TurpinverseBankExplanationMarkerSupportTests
{
    [Fact]
    public void BuildMarker_FormatsStablePrefix()
    {
        const string explanationId = "bte-invoice-receipt-001";
        var marker = TurpinverseBankTransactionExplanationSeeder.BuildMarker(explanationId);

        Assert.Equal($"{TurpinverseBankTransactionExplanationSeeder.DescriptionPrefix}{explanationId}", marker);
    }

    [Fact]
    public void CollectMarkersFromDescription_ParenthesisedCanonDescription_ExtractsMarker()
    {
        var marker = TurpinverseBankTransactionExplanationSeeder.BuildMarker("bte-001");
        var markers = new HashSet<string>(StringComparer.Ordinal);

        TurpinverseBankExplanationMarkerSupport.CollectMarkersFromDescription(
            $"Invoice payment received ({marker})",
            markers,
            TurpinverseBankTransactionExplanationSeeder.DescriptionPrefix);

        Assert.Contains(marker, markers);
    }

    [Fact]
    public void CollectMarkersFromDescription_TransferProbeDescription_ExtractsMarker()
    {
        var marker = TurpinverseBankTransactionExplanationSeeder.BuildMarker("bte-transfer-002");
        var markers = new HashSet<string>(StringComparer.Ordinal);

        TurpinverseBankExplanationMarkerSupport.CollectMarkersFromDescription(
            marker,
            markers,
            TurpinverseBankTransactionExplanationSeeder.DescriptionPrefix);

        Assert.Single(markers);
        Assert.Contains(marker, markers);
    }

    [Fact]
    public void CollectMarkersFromDescription_UnrelatedText_AddsNothing()
    {
        var markers = new HashSet<string>(StringComparer.Ordinal);

        TurpinverseBankExplanationMarkerSupport.CollectMarkersFromDescription(
            "Unrelated bank narrative",
            markers,
            TurpinverseBankTransactionExplanationSeeder.DescriptionPrefix);

        Assert.Empty(markers);
    }
}

#endif
