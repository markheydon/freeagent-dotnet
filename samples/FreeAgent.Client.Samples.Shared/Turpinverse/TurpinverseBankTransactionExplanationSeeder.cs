using System.Globalization;
using FreeAgent.Client;
using FreeAgent.Client.Samples.Shared.Probes;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

public sealed class TurpinverseBankTransactionExplanationSeeder
{
    public const string DescriptionPrefix = "turpinverse:bte:";

    private readonly TurpinverseBankTransactionExplanationCatalog _catalog;
    private readonly TurpinverseBankAccountSeeder _bankAccountSeeder;
    private readonly TurpinverseCompanyDates _companyDates;

    public TurpinverseBankTransactionExplanationSeeder(
        TurpinverseBankTransactionExplanationCatalog catalog,
        TurpinverseBankAccountSeeder bankAccountSeeder,
        TurpinverseCompanyDates companyDates)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _bankAccountSeeder = bankAccountSeeder ?? throw new ArgumentNullException(nameof(bankAccountSeeder));
        _companyDates = companyDates ?? throw new ArgumentNullException(nameof(companyDates));
    }

    public async Task<TurpinverseBankExplanationBulkSeedResult> CreateAllExplanationsAsync(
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
        var invoices = await TurpinverseDocumentReferences.LoadInvoicesByTurpinverseReferenceAsync(client, cancellationToken);
        var bills = await TurpinverseDocumentReferences.LoadBillsByTurpinverseReferenceAsync(client, cancellationToken);
        var bankMap = _bankAccountSeeder.CanonToFreeAgentBankAccountIds;

        if (bankMap.Count == 0)
        {
            throw new InvalidOperationException("Seed bank accounts before bank transaction explanations.");
        }

        var created = 0;
        var updated = 0;
        var failures = new List<TurpinverseBankExplanationSeedFailure>();
        var existingMarkers = await LoadExistingTurpinverseExplanationMarkersAsync(client, bankMap, minimumDate, cancellationToken)
            .ConfigureAwait(false);

        foreach (var canon in _catalog.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var marker = BuildMarker(canon.ExplanationId);
                var datedOn = TurpinverseSalesDateSupport.ClampToMinimum(
                    TurpinverseSalesDateSupport.ParseCanonDate(canon.DatedOn, nameof(canon.DatedOn)),
                    minimumDate);

                if (existingMarkers.Contains(marker))
                {
                    updated++;
                    continue;
                }

                if (canon is { FromBankAccountId: not null, ToBankAccountId: not null })
                {
                    await SeedTransferAsync(client, canon, bankMap, marker, datedOn, cancellationToken);
                }
                else if (canon.IsCapitalPurchase == true)
                {
                    await SeedCapitalPurchaseAsync(client, canon, bankMap, nominalCode, marker, datedOn, cancellationToken);
                }
                else if (!string.IsNullOrWhiteSpace(canon.InvoiceId))
                {
                    await SeedInvoiceReceiptAsync(client, canon, bankMap, invoices, marker, datedOn, cancellationToken);
                }
                else if (!string.IsNullOrWhiteSpace(canon.BillId))
                {
                    await SeedBillPaymentAsync(client, canon, bankMap, bills, marker, datedOn, cancellationToken);
                }
                else if (!string.IsNullOrWhiteSpace(canon.ProjectId) && canon.RebillType is not null)
                {
                    await SeedProjectPaymentOrRefundAsync(client, canon, bankMap, projects, nominalCode, marker, datedOn, cancellationToken);
                }
                else
                {
                    await SeedCategoryAsync(client, canon, bankMap, nominalCode, marker, datedOn, cancellationToken);
                }

                existingMarkers.Add(marker);
                created++;
            }
            catch (Exception ex) when (ex is InvalidOperationException or FreeAgentApiException)
            {
                failures.Add(new TurpinverseBankExplanationSeedFailure(canon.ExplanationId, ex.Message));
            }
        }

        return new TurpinverseBankExplanationBulkSeedResult(created, updated, failures);
    }

    public static string BuildMarker(string explanationId) => $"{DescriptionPrefix}{explanationId}";

    private static async Task<HashSet<string>> LoadExistingTurpinverseExplanationMarkersAsync(
        FreeAgentClient client,
        IReadOnlyDictionary<string, long> bankMap,
        DateOnly minimumDate,
        CancellationToken cancellationToken)
    {
        var markers = new HashSet<string>(StringComparer.Ordinal);

        foreach (var bankAccountId in bankMap.Values.Distinct())
        {
            var explanations = await client.BankTransactionExplanations.ListAsync(
                bankAccountId: bankAccountId,
                fromDate: minimumDate,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            foreach (var explanation in explanations)
            {
                TurpinverseBankExplanationMarkerSupport.CollectMarkersFromDescription(
                    explanation.Description,
                    markers,
                    DescriptionPrefix);
            }

            await foreach (var transaction in client.BankTransactions.ListAutoPagingAsync(
                               bankAccountId: bankAccountId,
                               fromDate: minimumDate,
                               cancellationToken: cancellationToken).ConfigureAwait(false))
            {
                TurpinverseBankExplanationMarkerSupport.CollectMarkersFromDescription(
                    transaction.Description,
                    markers,
                    DescriptionPrefix);
            }
        }

        return markers;
    }

    private static long ResolveOperatingAccountId(IReadOnlyDictionary<string, long> bankMap) =>
        bankMap.TryGetValue("bank-operating", out var id)
            ? id
            : bankMap.Values.First();

    private static async Task<long> UploadProbeTransactionAsync(
        FreeAgentClient client,
        long bankAccountId,
        DateOnly datedOn,
        decimal grossValue,
        string marker,
        CancellationToken cancellationToken)
    {
        var fitId = $"{marker}-{Guid.NewGuid():N}";
        await client.BankTransactions.UploadBankStatementAsync(
            new UploadBankStatementRequest(
            [
                new BankStatementTransaction
                {
                    DatedOn = datedOn,
                    Amount = grossValue,
                    Description = marker,
                    FitId = fitId,
                    TransactionType = BankStatementTransactionType.Other
                }
            ]),
            bankAccountId: bankAccountId,
            cancellationToken: cancellationToken);

        var uploaded = await client.BankTransactions.ListAsync(
            bankAccountId: bankAccountId,
            lastUploaded: true,
            cancellationToken: cancellationToken);

        var transactionId = BankTransactionExplanationWriteProbeSupport.TryResolveUploadedBankTransactionId(
            uploaded.Items,
            fitId);
        return transactionId
            ?? throw new InvalidOperationException(
                $"Bank upload for '{marker}' did not return a matching transaction (account {bankAccountId.ToString(CultureInfo.InvariantCulture)}).");
    }

    private static async Task WithUploadedProbeTransactionAsync(
        FreeAgentClient client,
        long bankAccountId,
        DateOnly datedOn,
        decimal grossValue,
        string marker,
        Func<long, CancellationToken, Task> createExplanationAsync,
        CancellationToken cancellationToken)
    {
        var bankTransactionId = await UploadProbeTransactionAsync(
            client,
            bankAccountId,
            datedOn,
            grossValue,
            marker,
            cancellationToken).ConfigureAwait(false);

        try
        {
            await createExplanationAsync(bankTransactionId, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            await TryDeleteProbeBankTransactionAsync(client, bankTransactionId, cancellationToken)
                .ConfigureAwait(false);
            throw;
        }
    }

    private static async Task TryDeleteProbeBankTransactionAsync(
        FreeAgentClient client,
        long bankTransactionId,
        CancellationToken cancellationToken)
    {
        try
        {
            await client.BankTransactions.DeleteBankTransactionAsync(bankTransactionId, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (FreeAgentApiException)
        {
            // Best-effort cleanup when explanation create fails after a probe upload.
        }
    }

    private static async Task SeedCategoryAsync(
        FreeAgentClient client,
        TurpinverseBankTransactionExplanation canon,
        IReadOnlyDictionary<string, long> bankMap,
        string nominalCode,
        string marker,
        DateOnly datedOn,
        CancellationToken cancellationToken)
    {
        var bankAccountId = ResolveOperatingAccountId(bankMap);
        await WithUploadedProbeTransactionAsync(
            client,
            bankAccountId,
            datedOn,
            canon.GrossValue,
            marker,
            async (bankTransactionId, ct) => await client.BankTransactionExplanations
                .CreateCategoryBankTransactionExplanationAsync(
                    CreateCategoryBankTransactionExplanationRequest.ForExistingTransaction(
                        bankTransactionId,
                        nominalCode,
                        datedOn,
                        canon.GrossValue,
                        $"{canon.Description} ({marker})"),
                    ct).ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task SeedProjectPaymentOrRefundAsync(
        FreeAgentClient client,
        TurpinverseBankTransactionExplanation canon,
        IReadOnlyDictionary<string, long> bankMap,
        Dictionary<string, Project> projects,
        string nominalCode,
        string marker,
        DateOnly datedOn,
        CancellationToken cancellationToken)
    {
        var bankAccountId = ResolveOperatingAccountId(bankMap);
        var contractReference = TurpinverseProjectMapper.BuildContractReference(canon.ProjectId!);
        if (!projects.TryGetValue(contractReference, out var project))
        {
            throw new InvalidOperationException($"No project for '{canon.ProjectId}'.");
        }

        var rebillType = TurpinverseRebillSupport.MapBillRebillType(canon.RebillType)
            ?? BillRebillType.Markup;

        await WithUploadedProbeTransactionAsync(
            client,
            bankAccountId,
            datedOn,
            canon.GrossValue,
            marker,
            async (bankTransactionId, ct) => await client.BankTransactionExplanations
                .CreatePaymentOrRefundBankTransactionExplanationAsync(
                    CreatePaymentOrRefundBankTransactionExplanationRequest.Create(
                        bankTransactionId,
                        project.ResourceId,
                        rebillType,
                        datedOn,
                        canon.GrossValue,
                        rebillFactor: canon.RebillFactor,
                        categoryNominalCode: nominalCode,
                        description: $"{canon.Description} ({marker})",
                        receiptReference: marker),
                    ct).ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task SeedInvoiceReceiptAsync(
        FreeAgentClient client,
        TurpinverseBankTransactionExplanation canon,
        IReadOnlyDictionary<string, long> bankMap,
        Dictionary<string, Invoice> invoices,
        string marker,
        DateOnly datedOn,
        CancellationToken cancellationToken)
    {
        var invoiceRef = TurpinverseInvoiceMapper.BuildReference(canon.InvoiceId!);
        if (!invoices.TryGetValue(invoiceRef, out var invoice))
        {
            throw new InvalidOperationException($"Invoice '{canon.InvoiceId}' not found.");
        }

        var bankAccountId = ResolveOperatingAccountId(bankMap);
        await WithUploadedProbeTransactionAsync(
            client,
            bankAccountId,
            datedOn,
            canon.GrossValue,
            marker,
            async (bankTransactionId, ct) => await client.BankTransactionExplanations
                .CreateInvoiceReceiptBankTransactionExplanationAsync(
                    CreateInvoiceReceiptBankTransactionExplanationRequest.Create(
                        bankTransactionId,
                        invoice.ResourceId,
                        datedOn,
                        canon.GrossValue,
                        description: $"{canon.Description} ({marker})"),
                    ct).ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task SeedBillPaymentAsync(
        FreeAgentClient client,
        TurpinverseBankTransactionExplanation canon,
        IReadOnlyDictionary<string, long> bankMap,
        Dictionary<string, Bill> bills,
        string marker,
        DateOnly datedOn,
        CancellationToken cancellationToken)
    {
        var billRef = TurpinverseBillMapper.BuildReference(canon.BillId!);
        if (!bills.TryGetValue(billRef, out var bill))
        {
            throw new InvalidOperationException($"Bill '{canon.BillId}' not found.");
        }

        var bankAccountId = ResolveOperatingAccountId(bankMap);
        await WithUploadedProbeTransactionAsync(
            client,
            bankAccountId,
            datedOn,
            canon.GrossValue,
            marker,
            async (bankTransactionId, ct) => await client.BankTransactionExplanations
                .CreateBillPaymentBankTransactionExplanationAsync(
                    CreateBillPaymentBankTransactionExplanationRequest.Create(
                        bankTransactionId,
                        bill.ResourceId,
                        datedOn,
                        canon.GrossValue,
                        description: $"{canon.Description} ({marker})"),
                    ct).ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task SeedTransferAsync(
        FreeAgentClient client,
        TurpinverseBankTransactionExplanation canon,
        IReadOnlyDictionary<string, long> bankMap,
        string marker,
        DateOnly datedOn,
        CancellationToken cancellationToken)
    {
        if (!bankMap.TryGetValue(canon.FromBankAccountId!, out var fromId)
            || !bankMap.TryGetValue(canon.ToBankAccountId!, out var toId))
        {
            throw new InvalidOperationException("Transfer canon rows require seeded from and to bank accounts.");
        }

        await WithUploadedProbeTransactionAsync(
            client,
            fromId,
            datedOn,
            canon.GrossValue,
            marker,
            async (bankTransactionId, ct) => await client.BankTransactionExplanations
                .CreateTransferBankTransactionExplanationAsync(
                    CreateTransferBankTransactionExplanationRequest.Create(
                        bankTransactionId,
                        toId,
                        datedOn,
                        canon.GrossValue,
                        $"{canon.Description} ({marker})"),
                    ct).ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task SeedCapitalPurchaseAsync(
        FreeAgentClient client,
        TurpinverseBankTransactionExplanation canon,
        IReadOnlyDictionary<string, long> bankMap,
        string nominalCode,
        string marker,
        DateOnly datedOn,
        CancellationToken cancellationToken)
    {
        var bankAccountId = ResolveOperatingAccountId(bankMap);
        const string defaultCapitalAssetLifeYears = "5";
        await WithUploadedProbeTransactionAsync(
            client,
            bankAccountId,
            datedOn,
            canon.GrossValue,
            marker,
            async (bankTransactionId, ct) => await client.BankTransactionExplanations
                .CreateCapitalAssetPurchaseBankTransactionExplanationAsync(
                    CreateCapitalAssetPurchaseBankTransactionExplanationRequest.Create(
                        bankTransactionId,
                        nominalCode,
                        datedOn,
                        canon.GrossValue,
                        assetLifeYears: defaultCapitalAssetLifeYears,
                        description: $"{canon.Description} ({marker})"),
                    ct).ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false);
    }
}

public sealed record TurpinverseBankExplanationSeedFailure(string ExplanationId, string Message);

public sealed record TurpinverseBankExplanationBulkSeedResult(
    int Created,
    int Updated,
    IReadOnlyList<TurpinverseBankExplanationSeedFailure> Failures);
