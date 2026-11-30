using System.Diagnostics;
using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

/// <summary>
/// Seeds all supported Turpinverse canon resources in dependency order.
/// </summary>
public sealed class TurpinverseSeedOrchestrator
{
    private readonly TurpinverseCanonCoordinator _canonCoordinator;
    private readonly TurpinverseContactSeeder _contactSeeder;
    private readonly TurpinverseProjectSeeder _projectSeeder;
    private readonly TurpinversePriceListItemSeeder _priceListItemSeeder;
    private readonly TurpinverseTaskSeeder _taskSeeder;
    private readonly TurpinverseInvoiceSeeder _invoiceSeeder;
    private readonly TurpinverseQuoteSeeder _quoteSeeder;
    private readonly TurpinverseCreditNoteSeeder _creditNoteSeeder;
    private readonly TurpinverseCreditNoteReconciliationSeeder _creditNoteReconciliationSeeder;
    private readonly TurpinverseBillSeeder _billSeeder;
    private readonly TurpinverseExpenseSeeder _expenseSeeder;
    private readonly TurpinverseNoteSeeder _noteSeeder;
    private readonly TurpinverseTimeslipSeeder _timeslipSeeder;
    private readonly TurpinverseBankAccountSeeder _bankAccountSeeder;
    private readonly TurpinverseBankTransactionExplanationSeeder _bankExplanationSeeder;

    public TurpinverseSeedOrchestrator(
        TurpinverseCanonCoordinator canonCoordinator,
        TurpinverseContactSeeder contactSeeder,
        TurpinverseProjectSeeder projectSeeder,
        TurpinversePriceListItemSeeder priceListItemSeeder,
        TurpinverseTaskSeeder taskSeeder,
        TurpinverseInvoiceSeeder invoiceSeeder,
        TurpinverseQuoteSeeder quoteSeeder,
        TurpinverseCreditNoteSeeder creditNoteSeeder,
        TurpinverseCreditNoteReconciliationSeeder creditNoteReconciliationSeeder,
        TurpinverseBillSeeder billSeeder,
        TurpinverseExpenseSeeder expenseSeeder,
        TurpinverseNoteSeeder noteSeeder,
        TurpinverseTimeslipSeeder timeslipSeeder,
        TurpinverseBankAccountSeeder bankAccountSeeder,
        TurpinverseBankTransactionExplanationSeeder bankExplanationSeeder)
    {
        _canonCoordinator = canonCoordinator ?? throw new ArgumentNullException(nameof(canonCoordinator));
        _contactSeeder = contactSeeder ?? throw new ArgumentNullException(nameof(contactSeeder));
        _projectSeeder = projectSeeder ?? throw new ArgumentNullException(nameof(projectSeeder));
        _priceListItemSeeder = priceListItemSeeder ?? throw new ArgumentNullException(nameof(priceListItemSeeder));
        _taskSeeder = taskSeeder ?? throw new ArgumentNullException(nameof(taskSeeder));
        _invoiceSeeder = invoiceSeeder ?? throw new ArgumentNullException(nameof(invoiceSeeder));
        _quoteSeeder = quoteSeeder ?? throw new ArgumentNullException(nameof(quoteSeeder));
        _creditNoteSeeder = creditNoteSeeder ?? throw new ArgumentNullException(nameof(creditNoteSeeder));
        _creditNoteReconciliationSeeder = creditNoteReconciliationSeeder ?? throw new ArgumentNullException(nameof(creditNoteReconciliationSeeder));
        _billSeeder = billSeeder ?? throw new ArgumentNullException(nameof(billSeeder));
        _expenseSeeder = expenseSeeder ?? throw new ArgumentNullException(nameof(expenseSeeder));
        _noteSeeder = noteSeeder ?? throw new ArgumentNullException(nameof(noteSeeder));
        _timeslipSeeder = timeslipSeeder ?? throw new ArgumentNullException(nameof(timeslipSeeder));
        _bankAccountSeeder = bankAccountSeeder ?? throw new ArgumentNullException(nameof(bankAccountSeeder));
        _bankExplanationSeeder = bankExplanationSeeder ?? throw new ArgumentNullException(nameof(bankExplanationSeeder));
    }

    /// <summary>
    /// Seeds Turpinverse canon 1.10 accounting fixtures in dependency order.
    /// </summary>
    public async Task<TurpinverseSeedRunResult> SeedAllAsync(
        FreeAgentClient client,
        IProgress<TurpinverseSeedStageProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _canonCoordinator.PrepareForBulkSeedAsync(cancellationToken).ConfigureAwait(false);

        var stopwatch = Stopwatch.StartNew();
        var stages = new List<TurpinverseSeedStageResult>();

        foreach (var stage in TurpinverseSeedStageOrder.All)
        {
            stages.Add(await RunStageAsync(
                stage,
                () => ExecuteStageAsync(stage, client, cancellationToken),
                progress,
                cancellationToken));

            if (stage == TurpinverseSeedStage.Contacts && stages[^1].Failures.Count > 0)
            {
                break;
            }
        }

        stopwatch.Stop();
        return new TurpinverseSeedRunResult(stages, stopwatch.Elapsed);
    }

    private async Task<(int Created, int Updated, IReadOnlyList<string> Failures)> ExecuteStageAsync(
        TurpinverseSeedStage stage,
        FreeAgentClient client,
        CancellationToken cancellationToken) =>
        stage switch
        {
            TurpinverseSeedStage.Contacts => await ExecuteBulkStageAsync(
                () => _contactSeeder.CreateAllOrganisationContactsAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static failure => failure.Message))),
            TurpinverseSeedStage.Projects => await ExecuteBulkStageAsync(
                () => _projectSeeder.CreateAllProjectsAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static failure => failure.Message))),
            TurpinverseSeedStage.PriceListItems => await ExecuteBulkStageAsync(
                () => _priceListItemSeeder.CreateAllPriceListItemsAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static f => f.Message))),
            TurpinverseSeedStage.Tasks => await ExecuteBulkStageAsync(
                () => _taskSeeder.CreateAllTurpinverseTasksAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static failure => failure.Message))),
            TurpinverseSeedStage.Invoices => await ExecuteBulkStageAsync(
                () => _invoiceSeeder.CreateAllInvoicesAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static failure => failure.Message))),
            TurpinverseSeedStage.Estimates => await ExecuteBulkStageAsync(
                () => _quoteSeeder.CreateAllQuotesAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static failure => failure.Message))),
            TurpinverseSeedStage.CreditNotes => await ExecuteBulkStageAsync(
                () => _creditNoteSeeder.CreateAllCreditNotesAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static failure => failure.Message))),
            TurpinverseSeedStage.CreditNoteReconciliations => await ExecuteBulkStageAsync(
                () => _creditNoteReconciliationSeeder.CreateAllReconciliationsAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static f => f.Message))),
            TurpinverseSeedStage.Bills => await ExecuteBulkStageAsync(
                () => _billSeeder.CreateAllBillsAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static failure => failure.Message))),
            TurpinverseSeedStage.Expenses => await ExecuteBulkStageAsync(
                () => _expenseSeeder.CreateAllExpensesAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static f => f.Message))),
            TurpinverseSeedStage.Notes => await ExecuteBulkStageAsync(
                () => _noteSeeder.CreateAllTurpinverseNotesAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static f => f.Message))),
            TurpinverseSeedStage.Timeslips => await ExecuteBulkStageAsync(
                () => _timeslipSeeder.CreateAllTurpinverseTimeslipsAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static f => f.Message))),
            TurpinverseSeedStage.BankAccounts => await ExecuteBulkStageAsync(
                () => _bankAccountSeeder.CreateAllBankAccountsAsync(client, refreshCanon: false, cancellationToken),
                static result => (result.Created.Count, result.Updated.Count, result.Failures.Select(static f => f.Message))),
            TurpinverseSeedStage.BankTransactionExplanations => await ExecuteBankExplanationsStageAsync(client, cancellationToken),
            _ => throw new InvalidOperationException($"Unsupported Turpinverse seed stage '{stage}'.")
        };

    private async Task<(int Created, int Updated, IReadOnlyList<string> Failures)> ExecuteBankExplanationsStageAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken)
    {
        var result = await _bankExplanationSeeder.CreateAllExplanationsAsync(client, refreshCanon: false, cancellationToken)
            .ConfigureAwait(false);
        return (result.Created, result.Updated, result.Failures.Select(static f => f.Message).ToList());
    }

    private static async Task<(int Created, int Updated, IReadOnlyList<string> Failures)> ExecuteBulkStageAsync<TBulkResult>(
        Func<Task<TBulkResult>> runStage,
        Func<TBulkResult, (int Created, int Updated, IEnumerable<string> Failures)> mapResult)
    {
        var result = await runStage().ConfigureAwait(false);
        var (created, updated, failures) = mapResult(result);
        return (created, updated, failures.ToList());
    }

    private static async Task<TurpinverseSeedStageResult> RunStageAsync(
        TurpinverseSeedStage stage,
        Func<Task<(int Created, int Updated, IReadOnlyList<string> Failures)>> runStage,
        IProgress<TurpinverseSeedStageProgress>? progress,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (created, updated, failures) = await runStage().ConfigureAwait(false);
        var result = new TurpinverseSeedStageResult(stage, created, updated, failures);
        progress?.Report(new TurpinverseSeedStageProgress(stage, result));
        return result;
    }
}
