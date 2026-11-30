namespace FreeAgent.Client.Samples.Shared.Turpinverse;

/// <summary>
/// Loads all Turpinverse canon files once per bulk seed run.
/// </summary>
public sealed class TurpinverseCanonCoordinator
{
    private readonly TurpinverseCanonClient _canonClient;
    private readonly TurpinverseContactCatalog _contactCatalog;
    private readonly TurpinverseProjectCatalog _projectCatalog;
    private readonly TurpinverseProjectTaskCatalog _taskCatalog;
    private readonly TurpinverseAccountingNoteCatalog _noteCatalog;
    private readonly TurpinverseCanonTimeslipCatalog _timeslipCatalog;
    private readonly TurpinverseExpenseCatalog _expenseCatalog;
    private readonly TurpinversePriceListItemCatalog _priceListItemCatalog;
    private readonly TurpinverseCreditNoteReconciliationCatalog _creditNoteReconciliationCatalog;
    private readonly TurpinverseCanonBankAccountCatalog _bankAccountCatalog;
    private readonly TurpinverseBankTransactionExplanationCatalog _bankExplanationCatalog;
    private readonly TurpinverseInvoiceCatalog _invoiceCatalog;
    private readonly TurpinverseQuoteCatalog _quoteCatalog;
    private readonly TurpinverseCreditNoteCatalog _creditNoteCatalog;
    private readonly TurpinverseBillCatalog _billCatalog;

    public TurpinverseCanonCoordinator(
        TurpinverseCanonClient canonClient,
        TurpinverseContactCatalog contactCatalog,
        TurpinverseProjectCatalog projectCatalog,
        TurpinverseProjectTaskCatalog taskCatalog,
        TurpinverseAccountingNoteCatalog noteCatalog,
        TurpinverseCanonTimeslipCatalog timeslipCatalog,
        TurpinverseExpenseCatalog expenseCatalog,
        TurpinversePriceListItemCatalog priceListItemCatalog,
        TurpinverseCreditNoteReconciliationCatalog creditNoteReconciliationCatalog,
        TurpinverseCanonBankAccountCatalog bankAccountCatalog,
        TurpinverseBankTransactionExplanationCatalog bankExplanationCatalog,
        TurpinverseInvoiceCatalog invoiceCatalog,
        TurpinverseQuoteCatalog quoteCatalog,
        TurpinverseCreditNoteCatalog creditNoteCatalog,
        TurpinverseBillCatalog billCatalog)
    {
        _canonClient = canonClient ?? throw new ArgumentNullException(nameof(canonClient));
        _contactCatalog = contactCatalog ?? throw new ArgumentNullException(nameof(contactCatalog));
        _projectCatalog = projectCatalog ?? throw new ArgumentNullException(nameof(projectCatalog));
        _taskCatalog = taskCatalog ?? throw new ArgumentNullException(nameof(taskCatalog));
        _noteCatalog = noteCatalog ?? throw new ArgumentNullException(nameof(noteCatalog));
        _timeslipCatalog = timeslipCatalog ?? throw new ArgumentNullException(nameof(timeslipCatalog));
        _expenseCatalog = expenseCatalog ?? throw new ArgumentNullException(nameof(expenseCatalog));
        _priceListItemCatalog = priceListItemCatalog ?? throw new ArgumentNullException(nameof(priceListItemCatalog));
        _creditNoteReconciliationCatalog = creditNoteReconciliationCatalog ?? throw new ArgumentNullException(nameof(creditNoteReconciliationCatalog));
        _bankAccountCatalog = bankAccountCatalog ?? throw new ArgumentNullException(nameof(bankAccountCatalog));
        _bankExplanationCatalog = bankExplanationCatalog ?? throw new ArgumentNullException(nameof(bankExplanationCatalog));
        _invoiceCatalog = invoiceCatalog ?? throw new ArgumentNullException(nameof(invoiceCatalog));
        _quoteCatalog = quoteCatalog ?? throw new ArgumentNullException(nameof(quoteCatalog));
        _creditNoteCatalog = creditNoteCatalog ?? throw new ArgumentNullException(nameof(creditNoteCatalog));
        _billCatalog = billCatalog ?? throw new ArgumentNullException(nameof(billCatalog));
    }

    /// <summary>
    /// Clears cached canon JSON and loads every catalog required by the bulk seed orchestrator.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task PrepareForBulkSeedAsync(CancellationToken cancellationToken = default)
    {
        _canonClient.ClearCache();
        _contactCatalog.InvalidateInMemory();
        _projectCatalog.InvalidateInMemory();
        _taskCatalog.InvalidateInMemory();
        _noteCatalog.InvalidateInMemory();
        _timeslipCatalog.InvalidateInMemory();
        _expenseCatalog.InvalidateInMemory();
        _priceListItemCatalog.InvalidateInMemory();
        _creditNoteReconciliationCatalog.InvalidateInMemory();
        _bankAccountCatalog.InvalidateInMemory();
        _bankExplanationCatalog.InvalidateInMemory();
        _invoiceCatalog.InvalidateInMemory();
        _quoteCatalog.InvalidateInMemory();
        _creditNoteCatalog.InvalidateInMemory();
        _billCatalog.InvalidateInMemory();

        await _contactCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _projectCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _taskCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _noteCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _timeslipCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _expenseCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _priceListItemCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _creditNoteReconciliationCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _bankAccountCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _bankExplanationCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _invoiceCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _quoteCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _creditNoteCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
        await _billCatalog.EnsureLoadedAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
    }
}
