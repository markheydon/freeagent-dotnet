using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

/// <summary>
/// Registers Turpinverse canon loading, seeders, and the bulk seed orchestrator.
/// </summary>
public static class TurpinverseSeedServiceCollectionExtensions
{
    /// <summary>
    /// Adds Turpinverse catalog, seeder, and orchestrator services for sample applications.
    /// </summary>
    public static IServiceCollection AddTurpinverseSeedServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<TurpinverseCanonOptions>(
            configuration.GetSection(TurpinverseCanonOptions.SectionName));
        services.AddHttpClient<TurpinverseCanonClient>();
        services.AddSingleton<TurpinverseCanonCoordinator>();
        services.AddSingleton<TurpinverseCompanyDates>();
        services.AddSingleton<TurpinverseContactCatalog>();
        services.AddSingleton<TurpinverseContactSeeder>();
        services.AddSingleton<TurpinverseProjectCatalog>();
        services.AddSingleton<TurpinverseProjectSeeder>();
        services.AddSingleton<TurpinverseProjectTaskCatalog>();
        services.AddSingleton<TurpinverseAccountingNoteCatalog>();
        services.AddSingleton<TurpinverseCanonTimeslipCatalog>();
        services.AddSingleton<TurpinverseExpenseCatalog>();
        services.AddSingleton<TurpinversePriceListItemCatalog>();
        services.AddSingleton<TurpinverseCreditNoteReconciliationCatalog>();
        services.AddSingleton<TurpinverseCanonBankAccountCatalog>();
        services.AddSingleton<TurpinverseBankTransactionExplanationCatalog>();
        services.AddSingleton<TurpinverseInvoiceCatalog>();
        services.AddSingleton<TurpinverseInvoiceSeeder>();
        services.AddSingleton<TurpinverseQuoteCatalog>();
        services.AddSingleton<TurpinverseQuoteSeeder>();
        services.AddSingleton<TurpinverseCreditNoteCatalog>();
        services.AddSingleton<TurpinverseCreditNoteSeeder>();
        services.AddSingleton<TurpinverseBillCatalog>();
        services.AddSingleton<TurpinverseBillSeeder>();
        services.AddSingleton<TurpinversePriceListItemSeeder>();
        services.AddSingleton<TurpinverseCreditNoteReconciliationSeeder>();
        services.AddSingleton<TurpinverseExpenseSeeder>();
        services.AddSingleton<TurpinverseTaskSeeder>();
        services.AddSingleton<TurpinverseTimeslipSeeder>();
        services.AddSingleton<TurpinverseNoteSeeder>();
        services.AddSingleton<TurpinverseBankAccountSeeder>();
        services.AddSingleton<TurpinverseBankTransactionExplanationSeeder>();
        services.AddSingleton<TurpinverseSeedOrchestrator>();

        return services;
    }
}
