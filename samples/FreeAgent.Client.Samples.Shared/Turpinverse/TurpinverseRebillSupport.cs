namespace FreeAgent.Client.Samples.Shared.Turpinverse;

internal static class TurpinverseRebillSupport
{
    public static BillRebillType? MapBillRebillType(string? rebillType) =>
        rebillType switch
        {
            "cost" => BillRebillType.Cost,
            "markup" => BillRebillType.Markup,
            "price" => BillRebillType.Price,
            _ => null
        };

    public static (BillRebillType? Type, decimal? Factor, long? RebillToProjectId)? TryLiftBillHeaderRebill(
        TurpinverseBill bill,
        IReadOnlyDictionary<string, long?> lineProjectIds)
    {
        var rebilledLines = bill.Lines
            .Where(static line => !string.IsNullOrWhiteSpace(line.RebillType))
            .ToList();

        if (rebilledLines.Count == 0)
        {
            return null;
        }

        var first = rebilledLines[0];
        foreach (var line in rebilledLines.Skip(1))
        {
            if (!string.Equals(line.RebillType, first.RebillType, StringComparison.OrdinalIgnoreCase)
                || line.RebillFactor != first.RebillFactor
                || !string.Equals(line.RebillToProjectId, first.RebillToProjectId, StringComparison.Ordinal))
            {
                return null;
            }
        }

        long? rebillProjectId = null;
        if (!string.IsNullOrWhiteSpace(first.RebillToProjectId)
            && lineProjectIds.TryGetValue(first.RebillToProjectId, out var resolved))
        {
            rebillProjectId = resolved;
        }

        return (MapBillRebillType(first.RebillType), first.RebillFactor, rebillProjectId);
    }
}
