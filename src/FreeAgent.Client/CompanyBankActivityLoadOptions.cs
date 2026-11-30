namespace FreeAgent.Client;

/// <summary>
/// Options for <see cref="Services.BankTransactions.BankTransactionsService.LoadCompanyBankActivityAsync"/>.
/// </summary>
public sealed class CompanyBankActivityLoadOptions
{
    /// <summary>
    /// When set, load only these bank accounts (via GET per id). When omitted or empty,
    /// all company accounts from <c>GET /v2/bank_accounts</c> are included (including hidden accounts).
    /// </summary>
    public IReadOnlyList<long>? BankAccountIds { get; init; }

    /// <summary>Optional inclusive start date for transactions and explanations.</summary>
    public DateOnly? FromDate { get; init; }

    /// <summary>Optional inclusive end date for transactions and explanations.</summary>
    public DateOnly? ToDate { get; init; }

    /// <summary>Optional <c>updated_since</c> filter for transactions and explanations.</summary>
    public DateTimeOffset? UpdatedSince { get; init; }

    /// <summary>
    /// Optional view filter applied only to the bank transaction list walk (not the explanation list).
    /// </summary>
    public BankTransactionView? View { get; init; }

    /// <summary>Sections to load. Defaults to <see cref="CompanyBankActivitySections.All"/>.</summary>
    public CompanyBankActivitySections Sections { get; init; } = CompanyBankActivitySections.All;
}
