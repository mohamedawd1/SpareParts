// ============================================================
// SpareParts.API/Controllers/DashboardController.cs
// REPLACE the existing file completely
// ============================================================
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpareParts.Application.Services.Interfaces;
using SpareParts.Infrastructure.Data;

namespace SpareParts.API.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(
    IReportsService  svc,
    AppDbContext     db) : ControllerBase
{
    // ── GET /api/dashboard/kpis ──────────────────────────────
    [HttpGet("kpis")]
    public async Task<IActionResult> Kpis()
    {
        var r = await svc.GetKpisAsync();
        return Ok(r.Data);
    }

    // ── GET /api/dashboard/profit-chart?period=7|30|90 ───────
    // Returns daily profit + sales for a line/bar chart
    [HttpGet("profit-chart")]
    public async Task<IActionResult> ProfitChart([FromQuery] int period = 30)
    {
        if (period <= 0 || period > 365) period = 30;

        var from = DateTime.UtcNow.Date.AddDays(-period + 1);
        var to   = DateTime.UtcNow.Date.AddDays(1);

        // Daily sales totals
        var salesData = await db.SaleInvoices
            .Where(i => i.CreatedAt >= from && i.CreatedAt < to)
            .GroupBy(i => i.CreatedAt.Date)
            .Select(g => new {
                Date        = g.Key,
                TotalSales  = g.Sum(i => i.TotalAmount),
                CashSales   = g.Where(i => i.SaleType == "Cash").Sum(i => (decimal?)i.TotalAmount) ?? 0,
                CreditSales = g.Where(i => i.SaleType == "Credit").Sum(i => (decimal?)i.TotalAmount) ?? 0,
            })
            .ToListAsync();

        // Daily profit from invoice items
        var profitData = await db.SaleInvoiceItems
            .Include(it => it.SaleInvoice)
            .Where(it => it.SaleInvoice.CreatedAt >= from &&
                         it.SaleInvoice.CreatedAt <  to)
            .GroupBy(it => it.SaleInvoice.CreatedAt.Date)
            .Select(g => new {
                Date   = g.Key,
                Profit = g.Sum(it => (it.UnitPrice - it.BuyPriceAtSale) * it.Quantity)
            })
            .ToListAsync();

        // Fuel daily profit
        var fuelProfit = await db.FuelTransactions
            .Where(t => t.TxType == "Sale" &&
                        t.CreatedAt >= from &&
                        t.CreatedAt <  to)
            .GroupBy(t => t.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Profit = g.Sum(t => t.Profit) })
            .ToListAsync();

        // Fill every day in range (including days with no sales)
        var days = Enumerable.Range(0, period)
            .Select(i => from.AddDays(i))
            .ToList();

        var result = days.Select(day => {
            var s = salesData.FirstOrDefault(x => x.Date == day);
            var p = profitData.FirstOrDefault(x => x.Date == day);
            var f = fuelProfit.FirstOrDefault(x => x.Date == day);
            return new {
                date        = day.ToString("yyyy-MM-dd"),
                label       = day.ToString("MM/dd"),
                totalSales  = s?.TotalSales  ?? 0,
                cashSales   = s?.CashSales   ?? 0,
                creditSales = s?.CreditSales ?? 0,
                profit      = (p?.Profit ?? 0) + (f?.Profit ?? 0)
            };
        }).ToList();

        return Ok(result);
    }

    // ── GET /api/dashboard/top-parts?limit=10 ────────────────
    // Best-selling parts by quantity and revenue
    [HttpGet("top-parts")]
    public async Task<IActionResult> TopParts([FromQuery] int limit = 10)
    {
        var data = await db.SaleInvoiceItems
            .Include(it => it.Part)
            .GroupBy(it => new { it.PartId, it.Part.Name })
            .Select(g => new {
                partId       = g.Key.PartId,
                partName     = g.Key.Name,
                totalQty     = g.Sum(it => it.Quantity),
                totalRevenue = g.Sum(it => it.LineTotal),
                totalProfit  = g.Sum(it => (it.UnitPrice - it.BuyPriceAtSale) * it.Quantity)
            })
            .OrderByDescending(x => x.totalQty)
            .Take(limit)
            .ToListAsync();

        return Ok(data);
    }

    // ── GET /api/dashboard/slow-parts?limit=10 ───────────────
    // Parts with most stock but fewest sales (slow-moving)
    [HttpGet("slow-parts")]
    public async Task<IActionResult> SlowParts([FromQuery] int limit = 10)
    {
        var soldPartIds = await db.SaleInvoiceItems
            .GroupBy(it => it.PartId)
            .Select(g => new { partId = g.Key, qty = g.Sum(it => it.Quantity) })
            .ToListAsync();

        var parts = await db.Parts
            .Where(p => p.Quantity > 0)
            .ToListAsync();

        var result = parts
            .Select(p => new {
                partId      = p.Id,
                partName    = p.Name,
                stockQty    = p.Quantity,
                stockValue  = p.BuyPrice * p.Quantity,
                totalSold   = soldPartIds.FirstOrDefault(s => s.partId == p.Id)?.qty ?? 0
            })
            .OrderBy(x => x.totalSold)
            .ThenByDescending(x => x.stockValue)
            .Take(limit)
            .ToList();

        return Ok(result);
    }

    // ── GET /api/dashboard/sales-by-type ─────────────────────
    // Pie chart: Cash vs Credit vs Workshop
    [HttpGet("sales-by-type")]
    public async Task<IActionResult> SalesByType()
    {
        var data = await db.SaleInvoices
            .GroupBy(i => i.SaleType)
            .Select(g => new {
                type  = g.Key,
                total = g.Sum(i => i.TotalAmount),
                count = g.Count()
            })
            .ToListAsync();

        return Ok(data);
    }

    // ── GET /api/dashboard/monthly-summary?months=6 ──────────
    // Bar chart: monthly totals
    [HttpGet("monthly-summary")]
    public async Task<IActionResult> MonthlySummary([FromQuery] int months = 6)
    {
        var from = DateTime.UtcNow.Date
            .AddMonths(-months + 1)
            .AddDays(1 - DateTime.UtcNow.Day); // start of month

        var data = await db.SaleInvoices
            .Where(i => i.CreatedAt >= from)
            .GroupBy(i => new { i.CreatedAt.Year, i.CreatedAt.Month })
            .Select(g => new {
                year        = g.Key.Year,
                month       = g.Key.Month,
                totalSales  = g.Sum(i => i.TotalAmount),
                cashSales   = g.Where(i => i.SaleType == "Cash").Sum(i => (decimal?)i.TotalAmount) ?? 0,
                creditSales = g.Where(i => i.SaleType == "Credit").Sum(i => (decimal?)i.TotalAmount) ?? 0,
            })
            .OrderBy(x => x.year).ThenBy(x => x.month)
            .ToListAsync();

        // Add profit per month
        var profitByMonth = await db.SaleInvoiceItems
            .Include(it => it.SaleInvoice)
            .Where(it => it.SaleInvoice.CreatedAt >= from)
            .GroupBy(it => new {
                it.SaleInvoice.CreatedAt.Year,
                it.SaleInvoice.CreatedAt.Month })
            .Select(g => new {
                year   = g.Key.Year,
                month  = g.Key.Month,
                profit = g.Sum(it => (it.UnitPrice - it.BuyPriceAtSale) * it.Quantity)
            })
            .ToListAsync();

        var result = data.Select(d => {
            var p = profitByMonth.FirstOrDefault(x => x.year == d.year && x.month == d.month);
            return new {
                label       = $"{d.month}/{d.year}",
                totalSales  = d.totalSales,
                cashSales   = d.cashSales,
                creditSales = d.creditSales,
                profit      = p?.profit ?? 0
            };
        });

        return Ok(result);
    }

    [HttpGet("/health")]
public IActionResult Health()
{
    return Ok("OK");
}
}
