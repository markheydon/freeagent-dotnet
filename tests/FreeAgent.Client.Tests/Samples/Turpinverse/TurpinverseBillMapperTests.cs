#if NET10_0
using FreeAgent.Client.Samples.Shared.Turpinverse;

namespace FreeAgent.Client.Tests.Samples.Turpinverse;

public class TurpinverseBillMapperTests
{
    private static readonly DateOnly MinimumDate = new(2026, 1, 1);

    [Fact]
    public void ToFreeAgentBill_LiftsHirePurchaseAndRebillHeader()
    {
        var bill = TurpinverseBillMapper.ToFreeAgentBill(
            new TurpinverseBill
            {
                BillId = "bill-003",
                BillNumber = "B-003",
                SupplierAccountId = "brazier-legal",
                IssueDate = "2026-06-01",
                DueDate = "2026-07-01",
                Currency = "GBP",
                IsPaidByHirePurchase = true,
                Lines =
                [
                    new TurpinverseBillLine
                    {
                        Description = "Advisory",
                        Quantity = 1,
                        UnitPrice = 100,
                        LineTotal = 100,
                        RebillType = "markup",
                        RebillFactor = 15,
                        RebillToProjectId = "palmer-identity-vault",
                        ProjectId = "palmer-identity-vault"
                    }
                ]
            },
            contactId: 1,
            projectId: 10,
            categoryNominalCode: "001",
            minimumDocumentDate: MinimumDate,
            lineProjectIds: new Dictionary<string, long?>(StringComparer.Ordinal)
            {
                ["palmer-identity-vault"] = 10
            });

        Assert.True(bill.IsPaidByHirePurchase);
        Assert.Equal(BillRebillType.Markup, bill.RebillType);
        Assert.Equal(15m, bill.RebillFactor);
        Assert.Equal(10L, bill.RebillToProjectId);
    }
}

#endif
