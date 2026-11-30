namespace FreeAgent.Client.Samples.Shared.Turpinverse;

public sealed class TurpinverseProjectTaskCatalog : TurpinverseJsonArrayCatalog<TurpinverseProjectTask>
{
    public TurpinverseProjectTaskCatalog(TurpinverseCanonClient client)
        : base(client, "project-tasks.json")
    {
    }
}

public sealed class TurpinverseAccountingNoteCatalog : TurpinverseJsonArrayCatalog<TurpinverseCanonNote>
{
    public TurpinverseAccountingNoteCatalog(TurpinverseCanonClient client)
        : base(client, "notes.json")
    {
    }
}

public sealed class TurpinverseCanonTimeslipCatalog : TurpinverseJsonArrayCatalog<TurpinverseCanonTimeslip>
{
    public TurpinverseCanonTimeslipCatalog(TurpinverseCanonClient client)
        : base(client, "timeslips.json")
    {
    }
}

public sealed class TurpinverseExpenseCatalog : TurpinverseJsonArrayCatalog<TurpinverseExpense>
{
    public TurpinverseExpenseCatalog(TurpinverseCanonClient client)
        : base(client, "expenses.json")
    {
    }
}

public sealed class TurpinversePriceListItemCatalog : TurpinverseJsonArrayCatalog<TurpinversePriceListItem>
{
    public TurpinversePriceListItemCatalog(TurpinverseCanonClient client)
        : base(client, "price-list-items.json")
    {
    }
}

public sealed class TurpinverseCreditNoteReconciliationCatalog : TurpinverseJsonArrayCatalog<TurpinverseCreditNoteReconciliation>
{
    public TurpinverseCreditNoteReconciliationCatalog(TurpinverseCanonClient client)
        : base(client, "credit-note-reconciliations.json")
    {
    }
}

public sealed class TurpinverseCanonBankAccountCatalog : TurpinverseJsonArrayCatalog<TurpinverseCanonBankAccount>
{
    public TurpinverseCanonBankAccountCatalog(TurpinverseCanonClient client)
        : base(client, "bank-accounts.json")
    {
    }
}

public sealed class TurpinverseBankTransactionExplanationCatalog : TurpinverseJsonArrayCatalog<TurpinverseBankTransactionExplanation>
{
    public TurpinverseBankTransactionExplanationCatalog(TurpinverseCanonClient client)
        : base(client, "bank-transaction-explanations.json")
    {
    }
}
