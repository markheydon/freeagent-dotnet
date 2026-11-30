using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

public sealed class TurpinverseBankAccountSeeder
{
    public const string CanonAccountNamePrefix = "turpinverse:";

    private readonly TurpinverseCanonBankAccountCatalog _catalog;

    private IReadOnlyDictionary<string, long> _canonIdToFreeAgentId = new Dictionary<string, long>(StringComparer.Ordinal);

    public TurpinverseBankAccountSeeder(TurpinverseCanonBankAccountCatalog catalog)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    public IReadOnlyDictionary<string, long> CanonToFreeAgentBankAccountIds => _canonIdToFreeAgentId;

    public async Task<TurpinverseBankAccountBulkSeedResult> CreateAllBankAccountsAsync(
        FreeAgentClient client,
        bool refreshCanon = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _catalog.EnsureLoadedAsync(refreshCanon, cancellationToken).ConfigureAwait(false);
        var existingByName = await LoadBankAccountsByNameAsync(client, cancellationToken);
        var map = new Dictionary<string, long>(StringComparer.Ordinal);
        var created = new List<BankAccount>();
        var updated = new List<BankAccount>();
        var failures = new List<TurpinverseBankAccountSeedFailure>();

        foreach (var canon in _catalog.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var displayName = $"{canon.Name} {CanonAccountNamePrefix}{canon.BankAccountId}";
                if (!existingByName.TryGetValue(displayName, out var account)
                    && !existingByName.TryGetValue(canon.Name, out account))
                {
                    account = await client.BankAccounts.CreateStandardBankAccountAsync(
                        CreateStandardBankAccountRequest.Create(
                            displayName,
                            openingBalance: 0m,
                            currency: ParseCurrency(canon.Currency)),
                        cancellationToken);
                    created.Add(account);
                }
                else
                {
                    updated.Add(account);
                }

                map[canon.BankAccountId] = account.ResourceId;
                existingByName[displayName] = account;
            }
            catch (Exception ex) when (ex is InvalidOperationException or FreeAgentApiException)
            {
                failures.Add(new TurpinverseBankAccountSeedFailure(canon.BankAccountId, ex.Message));
            }
        }

        _canonIdToFreeAgentId = map;
        return new TurpinverseBankAccountBulkSeedResult(created, updated, failures);
    }

    private static CurrencyCode ParseCurrency(string currency) =>
        Enum.TryParse<CurrencyCode>(currency, ignoreCase: true, out var parsed)
            ? parsed
            : CurrencyCode.GBP;

    private static async Task<Dictionary<string, BankAccount>> LoadBankAccountsByNameAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken)
    {
        var accounts = await client.BankAccounts.ListAsync(cancellationToken: cancellationToken);
        return accounts
            .Where(static a => !string.IsNullOrWhiteSpace(a.Name))
            .GroupBy(static a => a.Name!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                static g => g.Key,
                static g => g.FirstOrDefault(static a =>
                        a.Name!.Contains(CanonAccountNamePrefix, StringComparison.OrdinalIgnoreCase))
                    ?? g.First(),
                StringComparer.OrdinalIgnoreCase);
    }
}

public sealed record TurpinverseBankAccountSeedFailure(string BankAccountId, string Message);

public sealed record TurpinverseBankAccountBulkSeedResult(
    IReadOnlyList<BankAccount> Created,
    IReadOnlyList<BankAccount> Updated,
    IReadOnlyList<TurpinverseBankAccountSeedFailure> Failures);
