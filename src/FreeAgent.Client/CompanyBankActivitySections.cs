namespace FreeAgent.Client;

/// <summary>
/// Selects which parts of <see cref="CompanyBankActivity"/> to load.
/// </summary>
[Flags]
public enum CompanyBankActivitySections
{
    /// <summary>No sections.</summary>
    None = 0,

    /// <summary>Include <see cref="CompanyBankActivity.BankAccounts"/>.</summary>
    Accounts = 1,

    /// <summary>Include <see cref="CompanyBankActivity.BankTransactions"/>.</summary>
    Transactions = 2,

    /// <summary>Include <see cref="CompanyBankActivity.BankTransactionExplanations"/>.</summary>
    Explanations = 4,

    /// <summary>All sections.</summary>
    All = Accounts | Transactions | Explanations,
}
