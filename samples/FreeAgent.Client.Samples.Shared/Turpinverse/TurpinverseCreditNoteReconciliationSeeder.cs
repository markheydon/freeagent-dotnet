using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

public sealed class TurpinverseCreditNoteReconciliationSeeder
{
    private readonly TurpinverseCreditNoteReconciliationCatalog _catalog;
    private readonly TurpinverseCompanyDates _companyDates;

    public TurpinverseCreditNoteReconciliationSeeder(
        TurpinverseCreditNoteReconciliationCatalog catalog,
        TurpinverseCompanyDates companyDates)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _companyDates = companyDates ?? throw new ArgumentNullException(nameof(companyDates));
    }

    public async Task<TurpinverseCreditNoteReconciliationBulkSeedResult> CreateAllReconciliationsAsync(
        FreeAgentClient client,
        bool refreshCanon = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _catalog.EnsureLoadedAsync(refreshCanon, cancellationToken).ConfigureAwait(false);
        var invoices = await TurpinverseDocumentReferences.LoadInvoicesByTurpinverseReferenceAsync(client, cancellationToken);
        var creditNotes = await TurpinverseDocumentReferences.LoadCreditNotesByTurpinverseReferenceAsync(client, cancellationToken);
        var minimumDate = await _companyDates.GetMinimumDocumentDateAsync(client, cancellationToken);

        var created = new List<CreditNoteReconciliation>();
        var updated = new List<CreditNoteReconciliation>();
        var failures = new List<TurpinverseCreditNoteReconciliationSeedFailure>();
        var existingReconciliations = await client.CreditNoteReconciliations.ListAsync(cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        var reconciliationIndex = BuildReconciliationIndex(existingReconciliations);

        foreach (var reconciliation in _catalog.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var invoiceRef = TurpinverseInvoiceMapper.BuildReference(reconciliation.InvoiceId);
                var creditNoteRef = TurpinverseCreditNoteMapper.BuildReference(reconciliation.CreditNoteId);
                if (!invoices.TryGetValue(invoiceRef, out var invoice))
                {
                    throw new InvalidOperationException($"Invoice '{reconciliation.InvoiceId}' was not found in FreeAgent.");
                }

                if (!creditNotes.TryGetValue(creditNoteRef, out var creditNote))
                {
                    throw new InvalidOperationException($"Credit note '{reconciliation.CreditNoteId}' was not found in FreeAgent.");
                }

                if (creditNote.Status == CreditNoteStatus.Draft)
                {
                    creditNote = await client.CreditNotes.MarkCreditNoteAsSentAsync(
                        creditNote.ResourceId,
                        cancellationToken);
                }

                var datedOn = TurpinverseSalesDateSupport.ClampToMinimum(
                    TurpinverseSalesDateSupport.ParseCanonDate(reconciliation.DatedOn, nameof(reconciliation.DatedOn)),
                    minimumDate);

                var pairKey = (invoice.ResourceId, creditNote.ResourceId);
                reconciliationIndex.TryGetValue(pairKey, out var existing);

                if (existing is null)
                {
                    var newReconciliation = await client.CreditNoteReconciliations.CreateCreditNoteReconciliationAsync(
                        CreateCreditNoteReconciliationRequest.Create(
                            reconciliation.GrossValue,
                            invoice.ResourceId,
                            creditNote.ResourceId,
                            datedOn),
                        cancellationToken);
                    reconciliationIndex[pairKey] = newReconciliation;
                    created.Add(newReconciliation);
                }
                else
                {
                    var update = await client.CreditNoteReconciliations.UpdateCreditNoteReconciliationAsync(
                        existing.ResourceId,
                        UpdateCreditNoteReconciliationRequest.Create(
                            grossValue: reconciliation.GrossValue,
                            datedOn: datedOn),
                        cancellationToken);
                    reconciliationIndex[pairKey] = update;
                    updated.Add(update);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or FreeAgentApiException)
            {
                failures.Add(new TurpinverseCreditNoteReconciliationSeedFailure(
                    reconciliation.ReconciliationId,
                    ex.Message));
            }
        }

        return new TurpinverseCreditNoteReconciliationBulkSeedResult(created, updated, failures);
    }

    private static Dictionary<(long InvoiceId, long CreditNoteId), CreditNoteReconciliation> BuildReconciliationIndex(
        IReadOnlyList<CreditNoteReconciliation> reconciliations)
    {
        var index = new Dictionary<(long InvoiceId, long CreditNoteId), CreditNoteReconciliation>();
        foreach (var reconciliation in reconciliations)
        {
            if (reconciliation.InvoiceId is not long invoiceId || reconciliation.CreditNoteId is not long creditNoteId)
            {
                continue;
            }

            index.TryAdd((invoiceId, creditNoteId), reconciliation);
        }

        return index;
    }
}

public sealed record TurpinverseCreditNoteReconciliationSeedFailure(string ReconciliationId, string Message);

public sealed record TurpinverseCreditNoteReconciliationBulkSeedResult(
    IReadOnlyList<CreditNoteReconciliation> Created,
    IReadOnlyList<CreditNoteReconciliation> Updated,
    IReadOnlyList<TurpinverseCreditNoteReconciliationSeedFailure> Failures);
