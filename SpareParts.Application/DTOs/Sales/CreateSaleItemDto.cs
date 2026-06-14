// ============================================================
// Replace CreateSaleItemDto in Application/DTOs/Sales/
// ============================================================

// BEFORE:
// public record CreateSaleItemDto(int PartId, int Quantity, decimal UnitPrice);

// AFTER:
public record CreateSaleItemDto(
    int     PartId,
    int     Quantity,
    decimal UnitPrice,
    string  PartSource = "Stock",  // Stock | External | Workshop
    int?    MachineId  = null       // required if PartSource == "Workshop"
);

// ============================================================
// Replace SaleInvoiceItemDto in Application/DTOs/Sales/
// ============================================================

// AFTER:
public record SaleInvoiceItemDto(
    int     PartId,
    string  PartName,
    int     Quantity,
    decimal UnitPrice,
    decimal BuyPriceAtSale,
    decimal LineTotal,
    string  PartSource,    // Stock | External | Workshop
    int?    MachineId,
    string? MachineName
);