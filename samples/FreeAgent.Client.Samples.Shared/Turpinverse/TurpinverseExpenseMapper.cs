namespace FreeAgent.Client.Samples.Shared.Turpinverse;

internal static class TurpinverseExpenseMapper
{
    public const string ReferencePrefix = "turpinverse:";

    public static Expense ToFreeAgentExpense(
        TurpinverseExpense expense,
        long userId,
        string categoryNominalCode,
        DateOnly minimumDocumentDate,
        long? projectId,
        long? rebillToProjectId,
        string? attachmentBase64)
    {
        var datedOn = TurpinverseSalesDateSupport.ClampToMinimum(
            TurpinverseSalesDateSupport.ParseCanonDate(expense.ExpenseDate, nameof(expense.ExpenseDate)),
            minimumDocumentDate);

        var result = new Expense
        {
            UserId = userId,
            CategoryNominalCode = categoryNominalCode,
            DatedOn = datedOn,
            GrossValue = -Math.Abs(expense.Total),
            NativeGrossValue = -Math.Abs(expense.Total),
            Currency = ParseCurrency(expense.Currency),
            Description = $"{expense.Description} ({ReferencePrefix}{expense.ExpenseId}; persona={expense.PersonaId})",
            ReceiptReference = $"{ReferencePrefix}{expense.ExpenseId}",
            ProjectId = projectId,
            RebillToProjectId = expense.Billable ? rebillToProjectId ?? projectId : null,
            RebillType = expense.Billable && expense.MarkupPercent is > 0 ? BillRebillType.Markup : expense.Billable ? BillRebillType.Cost : null,
            RebillFactor = expense.MarkupPercent,
        };

        if (expense.HasReceipt == true && attachmentBase64 is not null)
        {
            result.AttachmentWrite = new ExpenseAttachmentWritePayload
            {
                Data = attachmentBase64,
                FileName = "receipt.png",
                ContentType = BillAttachmentContentType.Png,
                Description = "Turpinverse canon receipt"
            };
        }

        return result;
    }

    private static CurrencyCode ParseCurrency(string currency) =>
        Enum.TryParse<CurrencyCode>(currency, ignoreCase: true, out var parsed)
            ? parsed
            : CurrencyCode.GBP;
}
