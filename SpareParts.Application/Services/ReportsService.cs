// ============================================================
// IReportsService.cs
// ============================================================

// ============================================================
// ReportsService.cs
// ============================================================
using Microsoft.EntityFrameworkCore;
using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Drawer;
using SpareParts.Application.DTOs.Reports;
using SpareParts.Application.DTOs.Sales;
using SpareParts.Application.Services.Interfaces;
using SpareParts.Infrastructure.Data;

namespace SpareParts.Application.Services;

public class ReportsService(AppDbContext db) : IReportsService
{
    // ============================================================
    // 1. SALES REPORT
    // ============================================================
    public async Task<ServiceResult<SalesReportDto>> GetSalesReportAsync(DateTime from, DateTime to)
    {
        var toEnd = to.Date.AddDays(1); // inclusive end

        var invoices = await db.SaleInvoices
            .Include(i => i.Customer)
            .Include(i => i.Items)
            .Where(i => i.CreatedAt >= from.Date && i.CreatedAt < toEnd)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

        decimal totalSales = invoices.Sum(i => i.TotalAmount);
        decimal cashSales = invoices.Where(i => i.SaleType == "Cash").Sum(i => i.TotalAmount);
        decimal creditSales = invoices.Where(i => i.SaleType == "Credit").Sum(i => i.TotalAmount);

        // Profit = sum of (unitPrice - buyPriceAtSale) * quantity per item
        decimal totalProfit = invoices
            .SelectMany(i => i.Items)
            .Sum(it => (it.UnitPrice - it.BuyPriceAtSale) * it.Quantity);

        var invoiceDtos = invoices.Select(i => new SaleInvoiceDto(
            i.Id, i.InvoiceNumber, i.CustomerId,
            i.Customer?.Name, i.SaleType,
            i.TotalAmount, i.PaidAmount, i.Remaining,
            i.Notes, i.CreatedAt
        )).ToList();

        return ServiceResult<SalesReportDto>.Ok(
            new(totalSales, cashSales, creditSales, totalProfit, invoiceDtos));
    }

    // ============================================================
    // 2. CUSTOMER DEBTS
    // ============================================================
    public async Task<ServiceResult<List<CustomerDebtDto>>> GetCustomerDebtsAsync()
    {
        var result = await db.Customers
            .Where(c => c.TotalDebt > 0)
            .OrderByDescending(c => c.TotalDebt)
            .Select(c => new CustomerDebtDto(
                c.Id,
                c.Name,
                c.Phone,
                // Total invoiced = sum of all credit invoice totals
                db.SaleInvoices
                    .Where(i => i.CustomerId == c.Id && i.SaleType == "Credit")
                    .Sum(i => (decimal?)i.TotalAmount) ?? 0,
                // Total paid = total invoiced - current debt
                (db.SaleInvoices
                    .Where(i => i.CustomerId == c.Id && i.SaleType == "Credit")
                    .Sum(i => (decimal?)i.TotalAmount) ?? 0) - c.TotalDebt,
                c.TotalDebt
            ))
            .ToListAsync();

        return ServiceResult<List<CustomerDebtDto>>.Ok(result);
    }

    // ============================================================
    // 3. MACHINE BALANCES
    // ============================================================
    public async Task<ServiceResult<List<MachineBalanceDto>>> GetMachineBalancesAsync()
    {
        var result = await db.Machines
            .Include(m => m.Workshop)
            .OrderBy(m => m.Workshop.Name).ThenBy(m => m.Name)
            .Select(m => new MachineBalanceDto(
                m.Id,
                m.Name,
                m.WorkshopId,
                m.Workshop.Name,
                // Total taken = sum of TakeParts tx amounts
                db.MachineTransactions
                    .Where(t => t.MachineId == m.Id && t.TxType == "TakeParts")
                    .Sum(t => (decimal?)t.Amount) ?? 0,
                // Total collected = sum of PaymentCash + PaymentCredit
                db.MachineTransactions
                    .Where(t => t.MachineId == m.Id &&
                               (t.TxType == "PaymentCash" || t.TxType == "PaymentCredit"))
                    .Sum(t => (decimal?)t.Amount) ?? 0,
                m.Balance
            ))
            .ToListAsync();

        return ServiceResult<List<MachineBalanceDto>>.Ok(result);
    }

    // ============================================================
    // 4. DRAWER REPORT
    // ============================================================
    public async Task<ServiceResult<DrawerReportDto>> GetDrawerReportAsync(DateTime from, DateTime to)
    {
        var toEnd = to.Date.AddDays(1);

        // Start balance = BalanceAfter of the last tx BEFORE the range
        var lastBeforeRange = await db.DrawerTransactions
            .Where(t => t.CreatedAt < from.Date)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync();

        decimal startBalance = lastBeforeRange?.BalanceAfter ?? 0;

        var transactions = await db.DrawerTransactions
            .Where(t => t.CreatedAt >= from.Date && t.CreatedAt < toEnd)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync();

        // In = Deposit, Sale, MachinePayment, FuelSale, CustomerPayment
        var inTypes = new[] { "Deposit", "Sale", "MachinePayment", "FuelSale", "CustomerPayment" };
        var outTypes = new[] { "Withdraw", "SupplierPayment" };

        decimal totalIn = transactions.Where(t => inTypes.Contains(t.TxType)).Sum(t => t.Amount);
        decimal totalOut = transactions.Where(t => outTypes.Contains(t.TxType)).Sum(t => t.Amount);
        decimal endBalance = startBalance + totalIn - totalOut;

        var txDtos = transactions.Select(t => new DrawerTransactionDto(
            t.Id, t.TxType, t.Amount, t.BalanceAfter, t.Note, t.CreatedAt
        )).ToList();

        return ServiceResult<DrawerReportDto>.Ok(
            new(startBalance, totalIn, totalOut, endBalance, txDtos));
    }

    // ============================================================
    // 5. SUPPLIER DEBTS
    // ============================================================
    public async Task<ServiceResult<List<SupplierDebtDto>>> GetSupplierDebtsAsync()
    {
        var result = await db.Suppliers
            .OrderByDescending(s => s.Balance)
            .Select(s => new SupplierDebtDto(
                s.Id,
                s.Name,
                db.SupplierTransactions
                    .Where(t => t.SupplierId == s.Id && t.TxType == "Purchase")
                    .Sum(t => (decimal?)t.Amount) ?? 0,
                db.SupplierTransactions
                    .Where(t => t.SupplierId == s.Id && t.TxType == "Payment")
                    .Sum(t => (decimal?)t.Amount) ?? 0,
                s.Balance
            ))
            .ToListAsync();

        return ServiceResult<List<SupplierDebtDto>>.Ok(result);
    }

    // ============================================================
    // 6. DASHBOARD KPIs
    // ============================================================
    public async Task<ServiceResult<DashboardKpiDto>> GetKpisAsync()
    {
        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        // Today's sales amount
        decimal dailySales = await db.SaleInvoices
            .Where(i => i.CreatedAt >= today && i.CreatedAt < tomorrow)
            .SumAsync(i => (decimal?)i.TotalAmount) ?? 0;

        // Today's profit: (unitPrice - buyPriceAtSale) * qty for today's invoices
        decimal dailyProfit = await db.SaleInvoiceItems
            .Include(it => it.SaleInvoice)
            .Where(it => it.SaleInvoice.CreatedAt >= today && it.SaleInvoice.CreatedAt < tomorrow)
            .SumAsync(it => (decimal?)((it.UnitPrice - it.BuyPriceAtSale) * it.Quantity)) ?? 0;

        // Also add today's fuel profit
        decimal fuelProfit = await db.FuelTransactions
            .Where(t => t.TxType == "Sale" && t.CreatedAt >= today && t.CreatedAt < tomorrow)
            .SumAsync(t => (decimal?)t.Profit) ?? 0;

        dailyProfit += fuelProfit;

        // Drawer balance
        var drawer = await db.CashDrawer.FindAsync(1);
        decimal drawerBalance = drawer?.Balance ?? 0;

        // Total customer debt
        decimal totalCustomerDebt = await db.Customers.SumAsync(c => (decimal?)c.TotalDebt) ?? 0;

        // Total supplier debt
        decimal totalSupplierDebt = await db.Suppliers.SumAsync(s => (decimal?)s.Balance) ?? 0;

        // Low stock (quantity > 0 AND <= 5)
        int lowStockCount = await db.Parts
            .CountAsync(p => p.Quantity > 0 && p.Quantity <= 5);

        // Out of stock
        int outOfStockCount = await db.Parts.CountAsync(p => p.Quantity == 0);

        return ServiceResult<DashboardKpiDto>.Ok(new(
            dailySales, dailyProfit, drawerBalance,
            totalCustomerDebt, totalSupplierDebt,
            lowStockCount, outOfStockCount
        ));
    }
}


// ============================================================
// ReportsController.cs
// ============================================================

// ============================================================
// DashboardController.cs
// ============================================================
