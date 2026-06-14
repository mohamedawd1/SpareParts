namespace SpareParts.Application.DTOs.Sales;

public record SaleInvoiceItemDto(
    int PartId,
    string PartName,
    int Quantity,
    decimal UnitPrice,
    decimal BuyPriceAtSale,
    decimal LineTotal,
    string PartSource,    // Stock | External | Workshop
    int? MachineId,
    string? MachineName
);
