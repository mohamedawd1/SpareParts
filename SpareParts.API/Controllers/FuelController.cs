using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpareParts.Application.DTOs.Fuel;
using SpareParts.Infrastructure.Data;

[ApiController]
[Route("api/fuel")]
public class FuelController : ControllerBase
{
    private readonly IFuelService svc;
    private readonly AppDbContext db; // Replace YourDbContext with your actual DbContext type

    public FuelController(IFuelService svc, AppDbContext db)
    {
        this.svc = svc;
        this.db = db;
    }

    [HttpGet("state")] public async Task<IActionResult> State() => Ok((await svc.GetStateAsync()).Data);
    [HttpGet("sales")] public async Task<IActionResult> Sales([FromQuery] DateTime? from, [FromQuery] DateTime? to) => Ok((await svc.GetSalesAsync(from, to)).Data);
    [HttpPost("sales")] public async Task<IActionResult> Sell([FromBody] CreateFuelSaleDto dto) { var r = await svc.SellAsync(dto); return r.Success ? StatusCode(201, r.Data) : BadRequest(new { message = r.Message }); }
    [HttpPost("stock")] public async Task<IActionResult> AddStock([FromBody] AddFuelStockDto dto) { var r = await svc.AddStockAsync(dto); return r.Success ? StatusCode(201, r.Data) : BadRequest(new { message = r.Message }); }
    [HttpPut("prices")] public async Task<IActionResult> UpdatePrices([FromBody] UpdateFuelPricesDto dto) { var r = await svc.UpdatePricesAsync(dto); return r.Success ? Ok(r.Data) : BadRequest(new { message = r.Message }); }

    [HttpGet("invoices")]
    public async Task<IActionResult> GetFuelInvoices(
    [FromQuery] DateTime? from,
    [FromQuery] DateTime? to)
    {
        var q = db.FuelInvoices.AsQueryable();

        if (from.HasValue)
            q = q.Where(f => f.CreatedAt >= from.Value);

        if (to.HasValue)
            q = q.Where(f => f.CreatedAt <= to.Value.AddDays(1));

        var list = await q
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("invoices/{id:int}")]
    public async Task<IActionResult> GetFuelInvoice(int id)
    {
        var inv = await db.FuelInvoices.FindAsync(id);

        return inv is null
            ? NotFound()
            : Ok(inv);
    }
}