using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

internal static class TurpinverseDocumentReferences
{
    public static async Task<Dictionary<string, Invoice>> LoadInvoicesByTurpinverseReferenceAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken)
    {
        var byReference = new Dictionary<string, Invoice>(StringComparer.Ordinal);

        await foreach (var invoice in client.Invoices.ListAutoPagingAsync(view: InvoiceView.All, cancellationToken: cancellationToken))
        {
            if (invoice.Reference?.StartsWith(TurpinverseInvoiceMapper.ReferencePrefix, StringComparison.Ordinal) == true)
            {
                byReference[invoice.Reference] = invoice;
            }
        }

        return byReference;
    }

    public static async Task<Dictionary<string, CreditNote>> LoadCreditNotesByTurpinverseReferenceAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken)
    {
        var byReference = new Dictionary<string, CreditNote>(StringComparer.Ordinal);

        await foreach (var creditNote in client.CreditNotes.ListAutoPagingAsync(view: CreditNoteView.All, cancellationToken: cancellationToken))
        {
            if (creditNote.Reference?.StartsWith(TurpinverseCreditNoteMapper.ReferencePrefix, StringComparison.Ordinal) == true)
            {
                byReference[creditNote.Reference] = creditNote;
            }
        }

        return byReference;
    }

    public static async Task<Dictionary<string, Bill>> LoadBillsByTurpinverseReferenceAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken)
    {
        var byReference = new Dictionary<string, Bill>(StringComparer.Ordinal);

        await foreach (var bill in client.Bills.ListAutoPagingAsync(view: BillView.All, cancellationToken: cancellationToken))
        {
            if (bill.Reference?.StartsWith(TurpinverseBillMapper.ReferencePrefix, StringComparison.Ordinal) == true)
            {
                byReference[bill.Reference] = bill;
            }
        }

        return byReference;
    }
}
