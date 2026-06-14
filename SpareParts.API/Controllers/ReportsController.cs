using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpareParts.Application.Services.Interfaces;
using SpareParts.Infrastructure.Data;

namespace SpareParts.API.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportsService svc;
    private readonly AppDbContext db; // <- replace with your DbContext type

    public ReportsController(IReportsService svc, AppDbContext db)
    {
        this.svc = svc;
        this.db = db;
    }

    // GET /api/reports/sales?from=2026-01-01&to=2026-03-31
    [HttpGet("sales")]
    public async Task<IActionResult> Sales(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        var f = from ?? DateTime.UtcNow.Date;
        var t = to ?? DateTime.UtcNow.Date;

        if (f > t)
            return BadRequest(new { message = "تاريخ البداية يجب أن يكون قبل تاريخ النهاية" });

        var r = await svc.GetSalesReportAsync(f, t);
        return Ok(r.Data);
    }

    // GET /api/reports/customer-debts
    [HttpGet("customer-debts")]
    public async Task<IActionResult> CustomerDebts()
    {
        var r = await svc.GetCustomerDebtsAsync();
        return Ok(r.Data);
    }

    // GET /api/reports/machine-balances
    [HttpGet("machine-balances")]
    public async Task<IActionResult> MachineBalances()
    {
        var r = await svc.GetMachineBalancesAsync();
        return Ok(r.Data);
    }

    // GET /api/reports/drawer?from=2026-03-01&to=2026-03-31
    [HttpGet("drawer")]
    public async Task<IActionResult> Drawer(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        var f = from ?? DateTime.UtcNow.Date;
        var t = to ?? DateTime.UtcNow.Date;

        if (f > t)
            return BadRequest(new { message = "تاريخ البداية يجب أن يكون قبل تاريخ النهاية" });

        var r = await svc.GetDrawerReportAsync(f, t);
        return Ok(r.Data);
    }

    // GET /api/reports/supplier-debts
    [HttpGet("supplier-debts")]
    public async Task<IActionResult> SupplierDebts()
    {
        var r = await svc.GetSupplierDebtsAsync();
        return Ok(r.Data);
    }


    [HttpGet("returns-by-date")]
    public async Task<IActionResult> ReturnsByDate(DateTime date)
    {
        var day = date.Date;

        var r = await db.SaleReturns
            .Where(x => x.CreatedAt.Date == day)
            .Select(x => new { x.TotalRefund })
            .ToListAsync();

        return Ok(r);
    }
}

