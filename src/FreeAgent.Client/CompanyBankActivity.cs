namespace FreeAgent.Client;

/// <summary>
/// Company-wide bank activity: accounts, statement lines, and categorisation explanations.
/// </summary>
/// <remarks>
/// Produced by <see cref="Services.BankTransactions.BankTransactionsService.LoadCompanyBankActivityAsync"/>.
/// Collections hold existing FreeAgent resource models; this type is not a wire envelope.
/// </remarks>
public sealed class CompanyBankActivity
{
    /// <summary>Bank accounts included in the load when <see cref="CompanyBankActivitySections.Accounts"/> was requested.</summary>
    public IReadOnlyList<BankAccount> BankAccounts { get; init; } = [];

    /// <summary>Statement lines when <see cref="CompanyBankActivitySections.Transactions"/> was requested.</summary>
    public IReadOnlyList<BankTransaction> BankTransactions { get; init; } = [];

    /// <summary>
    /// Categorisation rows when <see cref="CompanyBankActivitySections.Explanations"/> was requested.
    /// </summary>
    public IReadOnlyList<BankTransactionExplanation> BankTransactionExplanations { get; init; } = [];
}
