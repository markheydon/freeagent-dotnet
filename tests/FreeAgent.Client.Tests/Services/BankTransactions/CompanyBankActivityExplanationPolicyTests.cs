using FreeAgent.Client;
using FreeAgent.Client.Services.BankTransactions;

namespace FreeAgent.Client.Tests.Services.BankTransactions;

public class CompanyBankActivityExplanationPolicyTests
{
    [Fact]
    public void ShouldFetchExplanationList_NonZeroUnexplainedAmount_ReturnsTrue()
    {
        var transactions = new List<BankTransaction>
        {
            new()
            {
                UnexplainedAmount = 10m,
                BankTransactionExplanations =
                [
                    CreateCompletePaymentExplanation(),
                ],
            },
        };

        Assert.True(CompanyBankActivityExplanationPolicy.ShouldFetchExplanationList(transactions));
    }

    [Fact]
    public void ShouldFetchExplanationList_IncompleteBillPayment_ReturnsTrue()
    {
        var transactions = new List<BankTransaction>
        {
            new()
            {
                UnexplainedAmount = 0m,
                BankTransactionExplanations =
                [
                    new BankTransactionExplanation
                    {
                        Url = "https://api.freeagent.com/v2/bank_transaction_explanations/2",
                        Type = BankTransactionExplanationType.BillPayment,
                        EntryType = "Cost of Sales",
                        GrossValue = -50m,
                    },
                ],
            },
        };

        transactions[0].BankTransactionExplanations![0].AttachCategory(SampleCategory());

        Assert.True(CompanyBankActivityExplanationPolicy.ShouldFetchExplanationList(transactions));
    }

    [Fact]
    public void ShouldFetchExplanationList_CompleteNestedExplanations_ReturnsFalse()
    {
        var transactions = new List<BankTransaction>
        {
            new()
            {
                UnexplainedAmount = 0m,
                BankTransactionExplanations = [CreateCompletePaymentExplanation()],
            },
        };

        Assert.False(CompanyBankActivityExplanationPolicy.ShouldFetchExplanationList(transactions));
    }

    [Fact]
    public void CollectNestedExplanations_DeduplicatesByResourceId_IgnoresZeroIds()
    {
        var shared = CreateCompletePaymentExplanation();
        var noUrl = new BankTransactionExplanation
        {
            Type = BankTransactionExplanationType.Payment,
            EntryType = "Accommodation",
            GrossValue = -10m,
        };
        noUrl.AttachCategory(SampleCategory());

        var transactions = new List<BankTransaction>
        {
            new()
            {
                BankTransactionExplanations = [shared, shared, noUrl],
            },
        };

        var collected = CompanyBankActivityExplanationPolicy.CollectNestedExplanations(transactions);

        Assert.Single(collected);
        Assert.Equal(1, collected[0].ResourceId);
    }

    private static BankTransactionExplanation CreateCompletePaymentExplanation()
    {
        var explanation = new BankTransactionExplanation
        {
            Url = "https://api.freeagent.com/v2/bank_transaction_explanations/1",
            Type = BankTransactionExplanationType.Payment,
            EntryType = "Accommodation",
            GrossValue = -100m,
        };
        explanation.AttachCategory(SampleCategory());
        return explanation;
    }

    private static Category SampleCategory() =>
        new()
        {
            Url = "https://api.freeagent.com/v2/categories/601",
            NominalCode = "601",
        };
}
