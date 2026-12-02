namespace FreeAgent.Client.Services.BankTransactions;

/// <summary>
/// Decides whether nested list explanations are complete enough to skip the explanation list.
/// </summary>
internal static class CompanyBankActivityExplanationPolicy
{
    /// <summary>
    /// Returns <see langword="true"/> when the per-account explanation list must be called.
    /// </summary>
    public static bool ShouldFetchExplanationList(IReadOnlyList<BankTransaction> transactions)
    {
        if (transactions.Count == 0)
        {
            return true;
        }

        foreach (var transaction in transactions)
        {
            if (transaction.UnexplainedAmount is decimal unexplained && unexplained != 0)
            {
                return true;
            }

            var nested = transaction.BankTransactionExplanations;
            if (nested is null || nested.Count == 0)
            {
                return true;
            }

            foreach (var explanation in nested)
            {
                if (!IsCompleteNestedExplanation(explanation))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Collects distinct nested explanations from loaded transactions.
    /// </summary>
    public static IReadOnlyList<BankTransactionExplanation> CollectNestedExplanations(
        IReadOnlyList<BankTransaction> transactions)
    {
        var byId = new Dictionary<long, BankTransactionExplanation>();

        foreach (var transaction in transactions)
        {
            if (transaction.BankTransactionExplanations is null)
            {
                continue;
            }

            foreach (var explanation in transaction.BankTransactionExplanations)
            {
                var id = explanation.ResourceId;
                if (id > 0)
                {
                    byId[id] = explanation;
                }
            }
        }

        return byId.Values.ToList();
    }

    /// <summary>
    /// Filters explanations to rows whose parent transaction was included in the transaction walk.
    /// </summary>
    public static IReadOnlyList<BankTransactionExplanation> FilterToLoadedTransactions(
        IReadOnlyList<BankTransactionExplanation> explanations,
        IReadOnlySet<long> loadedTransactionIds)
    {
        if (loadedTransactionIds.Count == 0)
        {
            return [];
        }

        var filtered = new List<BankTransactionExplanation>(explanations.Count);
        foreach (var explanation in explanations)
        {
            if (explanation.BankTransactionId is long transactionId && loadedTransactionIds.Contains(transactionId))
            {
                filtered.Add(explanation);
            }
        }

        return filtered;
    }

    private static bool IsCompleteNestedExplanation(BankTransactionExplanation explanation)
    {
        if (explanation.GrossValue is null || string.IsNullOrEmpty(explanation.EntryType))
        {
            return false;
        }

        if (explanation.Type is null)
        {
            return false;
        }

        if (string.IsNullOrEmpty(explanation.CategoryNominalCode) && explanation.Category is null)
        {
            return false;
        }

        return HasTransferLinkWhenRequired(explanation)
            && HasPaidBillWhenRequired(explanation)
            && HasPaidInvoiceWhenRequired(explanation)
            && HasStockItemWhenRequired(explanation)
            && HasCapitalAssetWhenRequired(explanation)
            && HasDisposedAssetWhenRequired(explanation)
            && HasPaidUserWhenRequired(explanation)
            && HasDirectContactWhenRequired(explanation);
    }

    private static bool HasTransferLinkWhenRequired(BankTransactionExplanation explanation)
    {
        if (explanation.Type is not BankTransactionExplanationType.TransferToAnotherAccount
            and not BankTransactionExplanationType.TransferFromAnotherAccount)
        {
            return true;
        }

        return explanation.LinkedTransferExplanationId is not null;
    }

    private static bool HasPaidBillWhenRequired(BankTransactionExplanation explanation)
    {
        return explanation.Type is not BankTransactionExplanationType.BillPayment
            and not BankTransactionExplanationType.BillRefund
            || explanation.PaidBillId is not null;
    }

    private static bool HasPaidInvoiceWhenRequired(BankTransactionExplanation explanation)
    {
        return explanation.Type is not BankTransactionExplanationType.InvoiceReceipt
            and not BankTransactionExplanationType.CreditNoteRefund
            || explanation.PaidInvoiceId is not null;
    }

    private static bool HasStockItemWhenRequired(BankTransactionExplanation explanation)
    {
        return explanation.Type is not BankTransactionExplanationType.PurchaseOfStock
            and not BankTransactionExplanationType.SaleOfStock
            || explanation.StockItemId is not null;
    }

    private static bool HasCapitalAssetWhenRequired(BankTransactionExplanation explanation)
    {
        return explanation.Type is not BankTransactionExplanationType.PurchaseOfCapitalAsset
            || explanation.CapitalAssetId is not null;
    }

    private static bool HasDisposedAssetWhenRequired(BankTransactionExplanation explanation)
    {
        return explanation.Type is not BankTransactionExplanationType.DisposalOfCapitalAsset
            || explanation.DisposedAssetId is not null;
    }

    private static bool HasPaidUserWhenRequired(BankTransactionExplanation explanation)
    {
        return explanation.Type is not BankTransactionExplanationType.MoneyPaidToUser
            and not BankTransactionExplanationType.MoneyReceivedFromUser
            || explanation.PaidUserId is not null;
    }

    private static bool HasDirectContactWhenRequired(BankTransactionExplanation explanation)
    {
        return explanation.Type is not BankTransactionExplanationType.ReceiptFromInitialDebtor
            and not BankTransactionExplanationType.PaymentToInitialCreditor
            || explanation.DirectContactId is not null;
    }
}
