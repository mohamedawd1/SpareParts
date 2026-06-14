namespace SpareParts.Application.DTOs.Fuel;

public record FuelStateDto(
    decimal StockLiters,
    decimal BuyPrice,
    decimal SellPrice,
    decimal DailySales,
    decimal DailyProfit,
    DateTime UpdatedAt
);

public record FuelSaleDto(
    int Id,
    decimal Liters,
    decimal Amount,
    decimal Profit,
    decimal BuyPrice,
    decimal SellPrice,
    DateTime CreatedAt
);
public record FuelInvoiceDto(
    int Id,
    string InvoiceNumber,
    decimal Liters,
    decimal Amount,
    decimal Profit,
    decimal BuyPrice,
    decimal SellPrice,
    string SaleType,          // NEW: Cash | Credit
    int? CustomerId,        // NEW
    string? CustomerName,      // NEW
    bool IsRefunded,
    decimal RefundedLiters,
    DateTime CreatedAt
);
public record CreateFuelSaleDto(decimal Amount, decimal Liters);

public record CreateFuelSaleResultDto(
    decimal Liters,
    decimal Amount,
    decimal Profit,
    decimal RemainingStock,
      decimal? DrawerBalance,        // null for credit
    decimal? CustomerDebt,         // NEW — set for credit
    string InvoiceNumber
  


);

public record AddFuelStockDto(decimal Amount, decimal Liters);

public record AddFuelStockResultDto(
    decimal LitersAdded,
    decimal NewStock,
    decimal Cost
);

public record UpdateFuelPricesDto(decimal BuyPrice, decimal SellPrice);




public record FuelReturnDto(
    int FuelInvoiceId,
    string InvoiceNumber,
    decimal LitersReturned,
    decimal RefundAmount,
    decimal NewFuelStock,
    decimal DrawerBalance
);

public record CreateFuelReturnDto(
    int FuelInvoiceId,
    decimal Liters,
    string? Reason
);
