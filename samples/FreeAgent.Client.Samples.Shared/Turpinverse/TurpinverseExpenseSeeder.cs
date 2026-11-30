using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

public sealed class TurpinverseExpenseSeeder
{
    private readonly TurpinverseExpenseCatalog _catalog;
    private readonly TurpinverseCanonClient _canonClient;
    private readonly TurpinverseCompanyDates _companyDates;

    public TurpinverseExpenseSeeder(
        TurpinverseExpenseCatalog catalog,
        TurpinverseCanonClient canonClient,
        TurpinverseCompanyDates companyDates)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _canonClient = canonClient ?? throw new ArgumentNullException(nameof(canonClient));
        _companyDates = companyDates ?? throw new ArgumentNullException(nameof(companyDates));
    }

    public async Task<TurpinverseExpenseBulkSeedResult> CreateAllExpensesAsync(
        FreeAgentClient client,
        bool refreshCanon = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _catalog.EnsureLoadedAsync(refreshCanon, cancellationToken).ConfigureAwait(false);
        var minimumDate = await _companyDates.GetMinimumDocumentDateAsync(client, cancellationToken);
        var nominalCode = await TurpinverseOrganisationContactResolution.ResolveDefaultExpenseCategoryNominalCodeAsync(
            client,
            cancellationToken);
        var projects = await TurpinverseProjectResolution.LoadProjectsByContractReferenceAsync(client, cancellationToken);
        var currentUser = await client.Users.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.TryGetResourceId(out var userId))
        {
            throw new InvalidOperationException("Could not parse the current user ID.");
        }

        string? receiptBase64 = null;
        if (_catalog.Items.Any(static e => e.HasReceipt == true))
        {
            var receiptBytes = await _canonClient.LoadBytesAsync("fixtures/receipt.png", cancellationToken)
                .ConfigureAwait(false);
            receiptBase64 = Convert.ToBase64String(receiptBytes);
        }

        var existing = await LoadExpensesByReceiptReferenceAsync(client, cancellationToken);
        var created = new List<Expense>();
        var updated = new List<Expense>();
        var failures = new List<TurpinverseExpenseSeedFailure>();

        foreach (var expense in _catalog.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var lineProjectIds = TurpinverseProjectResolution.BuildLineProjectIds(
                    [expense.ProjectId, expense.BillableToProjectId],
                    projects);
                long? projectId = expense.ProjectId is not null && lineProjectIds.TryGetValue(expense.ProjectId, out var direct)
                    ? direct
                    : null;
                long? rebillProjectId = expense.BillableToProjectId is not null
                                         && lineProjectIds.TryGetValue(expense.BillableToProjectId, out var rebill)
                    ? rebill
                    : projectId;

                var desired = TurpinverseExpenseMapper.ToFreeAgentExpense(
                    expense,
                    userId,
                    nominalCode,
                    minimumDate,
                    projectId,
                    rebillProjectId,
                    expense.HasReceipt == true ? receiptBase64 : null);

                var reference = desired.ReceiptReference!;
                if (!existing.TryGetValue(reference, out var match))
                {
                    var newExpense = await client.Expenses.CreateExpenseAsync(desired, cancellationToken);
                    existing[reference] = newExpense;
                    created.Add(newExpense);
                }
                else
                {
                    var current = await client.Expenses.GetExpenseAsync(match.ResourceId, cancellationToken);
                    current.Description = desired.Description;
                    current.GrossValue = desired.GrossValue;
                    current.NativeGrossValue = desired.NativeGrossValue;
                    current.DatedOn = desired.DatedOn;
                    current.ProjectId = desired.ProjectId;
                    current.RebillToProjectId = desired.RebillToProjectId;
                    current.RebillType = desired.RebillType;
                    current.RebillFactor = desired.RebillFactor;
                    current.AttachmentWrite = desired.AttachmentWrite;
                    var updatedExpense = await client.Expenses.UpdateExpenseAsync(match.ResourceId, current, cancellationToken);
                    existing[reference] = updatedExpense;
                    updated.Add(updatedExpense);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or FreeAgentApiException)
            {
                failures.Add(new TurpinverseExpenseSeedFailure(expense.ExpenseId, ex.Message));
            }
        }

        return new TurpinverseExpenseBulkSeedResult(created, updated, failures);
    }

    private static async Task<Dictionary<string, Expense>> LoadExpensesByReceiptReferenceAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken)
    {
        var byReference = new Dictionary<string, Expense>(StringComparer.Ordinal);

        await foreach (var expense in client.Expenses.ListAutoPagingAsync(cancellationToken: cancellationToken))
        {
            if (expense.ReceiptReference?.StartsWith(TurpinverseExpenseMapper.ReferencePrefix, StringComparison.Ordinal) == true)
            {
                byReference[expense.ReceiptReference] = expense;
            }
        }

        return byReference;
    }
}

public sealed record TurpinverseExpenseSeedFailure(string ExpenseId, string Message);

public sealed record TurpinverseExpenseBulkSeedResult(
    IReadOnlyList<Expense> Created,
    IReadOnlyList<Expense> Updated,
    IReadOnlyList<TurpinverseExpenseSeedFailure> Failures);
