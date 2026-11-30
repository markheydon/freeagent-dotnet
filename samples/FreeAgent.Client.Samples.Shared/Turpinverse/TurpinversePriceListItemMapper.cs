namespace FreeAgent.Client.Samples.Shared.Turpinverse;

internal static class TurpinversePriceListItemMapper
{
    public static CreatePriceListItemRequest ToCreateRequest(TurpinversePriceListItem item) =>
        new()
        {
            Code = item.Code,
            Description = item.Description,
            Price = item.Price,
            Quantity = item.Quantity,
            ItemType = MapItemType(item.ItemType),
            VatStatus = MapVatStatus(item.VatStatus)
        };

    public static UpdatePriceListItemRequest ToUpdateRequest(TurpinversePriceListItem item) =>
        new()
        {
            Code = item.Code,
            Description = item.Description,
            Price = item.Price,
            Quantity = item.Quantity,
            ItemType = MapItemType(item.ItemType),
            VatStatus = MapVatStatus(item.VatStatus)
        };

    private static InvoiceItemType MapItemType(string itemType) =>
        itemType.Equals("Products", StringComparison.OrdinalIgnoreCase)
            ? InvoiceItemType.Products
            : InvoiceItemType.Services;

    private static PriceListItemVatStatus MapVatStatus(string vatStatus) =>
        vatStatus switch
        {
            "reduced" => PriceListItemVatStatus.Reduced,
            "standard" => PriceListItemVatStatus.Standard,
            "zero" => PriceListItemVatStatus.Zero,
            "out_of_scope" => PriceListItemVatStatus.OutOfScope,
            _ => PriceListItemVatStatus.Standard
        };
}
