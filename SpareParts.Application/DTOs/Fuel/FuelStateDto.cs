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

public record CreateFuelSaleDto(decimal Amount, decimal Liters);

public record CreateFuelSaleResultDto(
    decimal Liters,
    decimal Amount,
    decimal Profit,
    decimal RemainingStock,
    decimal DrawerBalance
);

public record AddFuelStockDto(decimal Amount, decimal Liters);

public record AddFuelStockResultDto(
    decimal LitersAdded,
    decimal NewStock,
    decimal Cost
);

public record UpdateFuelPricesDto(decimal BuyPrice, decimal SellPrice);
