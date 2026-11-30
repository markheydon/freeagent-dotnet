using FreeAgent.Client;

namespace FreeAgent.Client.Samples.Shared.Turpinverse;

public sealed class TurpinversePriceListItemSeeder
{
    private readonly TurpinversePriceListItemCatalog _catalog;

    public TurpinversePriceListItemSeeder(TurpinversePriceListItemCatalog catalog)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    public async Task<TurpinversePriceListItemBulkSeedResult> CreateAllPriceListItemsAsync(
        FreeAgentClient client,
        bool refreshCanon = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        await _catalog.EnsureLoadedAsync(refreshCanon, cancellationToken).ConfigureAwait(false);
        var existing = await LoadByCodeAsync(client, cancellationToken);
        var created = new List<PriceListItem>();
        var updated = new List<PriceListItem>();
        var failures = new List<TurpinversePriceListItemSeedFailure>();

        foreach (var item in _catalog.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                if (!existing.TryGetValue(item.Code, out var match))
                {
                    var newItem = await client.PriceListItems.CreatePriceListItemAsync(
                        TurpinversePriceListItemMapper.ToCreateRequest(item),
                        cancellationToken);
                    existing[item.Code] = newItem;
                    created.Add(newItem);
                }
                else
                {
                    var updatedItem = await client.PriceListItems.UpdatePriceListItemAsync(
                        match.ResourceId,
                        TurpinversePriceListItemMapper.ToUpdateRequest(item),
                        cancellationToken);
                    existing[item.Code] = updatedItem;
                    updated.Add(updatedItem);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or FreeAgentApiException)
            {
                failures.Add(new TurpinversePriceListItemSeedFailure(item.Code, ex.Message));
            }
        }

        return new TurpinversePriceListItemBulkSeedResult(created, updated, failures);
    }

    private static async Task<Dictionary<string, PriceListItem>> LoadByCodeAsync(
        FreeAgentClient client,
        CancellationToken cancellationToken)
    {
        var items = await client.PriceListItems.ListAsync(cancellationToken: cancellationToken);
        return items
            .Where(static item => !string.IsNullOrWhiteSpace(item.Code))
            .ToDictionary(static item => item.Code!, StringComparer.OrdinalIgnoreCase);
    }
}

public sealed record TurpinversePriceListItemSeedFailure(string Code, string Message);

public sealed record TurpinversePriceListItemBulkSeedResult(
    IReadOnlyList<PriceListItem> Created,
    IReadOnlyList<PriceListItem> Updated,
    IReadOnlyList<TurpinversePriceListItemSeedFailure> Failures);
