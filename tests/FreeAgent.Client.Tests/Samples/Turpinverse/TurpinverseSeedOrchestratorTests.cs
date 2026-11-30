#if NET10_0
using FreeAgent.Client.Samples.Shared.Turpinverse;

namespace FreeAgent.Client.Tests.Samples.Turpinverse;

public class TurpinverseSeedOrchestratorTests
{
    [Fact]
    public async Task SeedAllAsync_NullClient_ThrowsArgumentNullException()
    {
        var orchestrator = CreateOrchestrator();

        await Assert.ThrowsAsync<ArgumentNullException>(() => orchestrator.SeedAllAsync(null!));
    }

    private static TurpinverseSeedOrchestrator CreateOrchestrator()
    {
        var canonClient = new TurpinverseCanonClient(
            new HttpClient(),
            Microsoft.Extensions.Options.Options.Create(new TurpinverseCanonOptions()));
        var contactCatalog = new TurpinverseContactCatalog(canonClient);
        var projectCatalog = new TurpinverseProjectCatalog(canonClient);
        var taskCatalog = new TurpinverseProjectTaskCatalog(canonClient);
        var noteCatalog = new TurpinverseAccountingNoteCatalog(canonClient);
        var timeslipCatalog = new TurpinverseCanonTimeslipCatalog(canonClient);
        var expenseCatalog = new TurpinverseExpenseCatalog(canonClient);
        var priceListCatalog = new TurpinversePriceListItemCatalog(canonClient);
        var reconciliationCatalog = new TurpinverseCreditNoteReconciliationCatalog(canonClient);
        var bankAccountCatalog = new TurpinverseCanonBankAccountCatalog(canonClient);
        var bankExplanationCatalog = new TurpinverseBankTransactionExplanationCatalog(canonClient);
        var companyDates = new TurpinverseCompanyDates();
        var taskSeeder = new TurpinverseTaskSeeder(taskCatalog, projectCatalog);
        var bankAccountSeeder = new TurpinverseBankAccountSeeder(bankAccountCatalog);

        var invoiceCatalog = new TurpinverseInvoiceCatalog(canonClient);
        var quoteCatalog = new TurpinverseQuoteCatalog(canonClient);
        var creditNoteCatalog = new TurpinverseCreditNoteCatalog(canonClient);
        var billCatalog = new TurpinverseBillCatalog(canonClient);

        return new TurpinverseSeedOrchestrator(
            new TurpinverseCanonCoordinator(
                canonClient,
                contactCatalog,
                projectCatalog,
                taskCatalog,
                noteCatalog,
                timeslipCatalog,
                expenseCatalog,
                priceListCatalog,
                reconciliationCatalog,
                bankAccountCatalog,
                bankExplanationCatalog,
                invoiceCatalog,
                quoteCatalog,
                creditNoteCatalog,
                billCatalog),
            new TurpinverseContactSeeder(contactCatalog),
            new TurpinverseProjectSeeder(projectCatalog, contactCatalog),
            new TurpinversePriceListItemSeeder(priceListCatalog),
            taskSeeder,
            new TurpinverseInvoiceSeeder(
                invoiceCatalog,
                contactCatalog,
                projectCatalog,
                companyDates),
            new TurpinverseQuoteSeeder(
                quoteCatalog,
                contactCatalog,
                projectCatalog,
                companyDates),
            new TurpinverseCreditNoteSeeder(
                creditNoteCatalog,
                contactCatalog,
                companyDates),
            new TurpinverseCreditNoteReconciliationSeeder(reconciliationCatalog, companyDates),
            new TurpinverseBillSeeder(
                billCatalog,
                contactCatalog,
                projectCatalog,
                companyDates),
            new TurpinverseExpenseSeeder(expenseCatalog, canonClient, companyDates),
            new TurpinverseNoteSeeder(noteCatalog, contactCatalog, projectCatalog),
            new TurpinverseTimeslipSeeder(timeslipCatalog, taskCatalog, companyDates, taskSeeder),
            bankAccountSeeder,
            new TurpinverseBankTransactionExplanationSeeder(bankExplanationCatalog, bankAccountSeeder, companyDates));
    }
}

#endif
