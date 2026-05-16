public record SaleInvoiceItemDto(
    int PartId,
    string PartName,
    int Quantity,
    decimal UnitPrice,
    decimal BuyPriceAtSale,
    decimal LineTotal
);

