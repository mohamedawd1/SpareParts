using SpareParts.Application.DTOs.Drawer;
using static System.Net.Mime.MediaTypeNames;

namespace SpareParts.Application.DTOs.Reports;

public record SalesReportDto(
    decimal TotalSales,
    decimal CashSales,
    decimal CreditSales,
    decimal TotalProfit,
    List<SpareParts.Application.DTOs.Sales.SaleInvoiceDto> Invoices
);

public record CustomerDebtDto(
    int CustomerId,
    string Name,
    string? Phone,
    decimal TotalInvoiced,
    decimal TotalPaid,
    decimal RemainingDebt
);

public record MachineBalanceDto(
    int MachineId,
    string MachineName,
    int WorkshopId,
    string WorkshopName,
    decimal TotalTaken,
    decimal TotalCollected,
    decimal Balance
);

public record DrawerReportDto(
    decimal StartBalance,
    decimal TotalIn,
    decimal TotalOut,
    decimal EndBalance,
    List<DrawerTransactionDto> Transactions
);

public record SupplierDebtDto(
    int SupplierId,
    string Name,
    decimal TotalPurchased,
    decimal TotalPaid,
    decimal Balance
);

public record DashboardKpiDto(
    decimal DailySales,
    decimal DailyProfit,
    decimal DrawerBalance,
    decimal TotalCustomerDebt,
    decimal TotalSupplierDebt,
    int LowStockCount,
    int OutOfStockCount
);