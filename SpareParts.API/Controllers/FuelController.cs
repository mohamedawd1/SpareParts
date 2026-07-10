using Microsoft.AspNetCore.Mvc;
using SpareParts.Application.DTOs.Fuel;
using SpareParts.Application.Services.Interfaces;

namespace SpareParts.API.Controllers;

[ApiController]
[Route("api/fuel")]
public class FuelController(IFuelService svc) : ControllerBase
{
    // GET /api/fuel/state
    [HttpGet("state")]
    public async Task<IActionResult> State()
        => Ok((await svc.GetStateAsync()).Data);

    // GET /api/fuel/sales?from=&to=
    [HttpGet("sales")]
    public async Task<IActionResult> Sales(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
        => Ok((await svc.GetSalesAsync(from, to)).Data);

    // GET /api/fuel/invoices?from=&to=
    // NEW endpoint — returns full invoice records including customer
    [HttpGet("invoices")]
    public async Task<IActionResult> Invoices(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
        => Ok((await svc.GetInvoicesAsync(from, to)).Data);

    // GET /api/fuel/invoices/{id}
    [HttpGet("invoices/{id:int}")]
    public async Task<IActionResult> GetInvoice(int id)
    {
        var r = await svc.GetInvoiceByIdAsync(id);
        return r.Success ? Ok(r.Data) : NotFound(new { message = r.Message });
    }

    // POST /api/fuel/sales
    // UPDATED: now accepts SaleType (Cash|Credit) and CustomerId
    [HttpPost("sales")]
    public async Task<IActionResult> Sell([FromBody] CreateFuelSaleDto dto)
    {
        // Validate sale type
        if (dto.SaleType != "Cash" && dto.SaleType != "Credit")
            return BadRequest(new { message = "نوع البيع يجب أن يكون Cash أو Credit" });

        if (dto.SaleType == "Credit" && (dto.CustomerId == null || dto.CustomerId == 0))
            return BadRequest(new { message = "البيع الآجَل يتطلب اختيار عميل" });

        if (dto.Liters <= 0)
            return BadRequest(new { message = "الكمية يجب أن تكون أكبر من صفر" });

        if (dto.Amount <= 0)
            return BadRequest(new { message = "المبلغ يجب أن يكون أكبر من صفر" });

        var r = await svc.SellAsync(dto);
        return r.HttpCode switch
        {
            201 => StatusCode(201, r.Data),
            404 => NotFound(new { message = r.Message }),
            _   => BadRequest(new { message = r.Message })
        };
    }

    // POST /api/fuel/stock
    [HttpPost("stock")]
    public async Task<IActionResult> AddStock([FromBody] AddFuelStockDto dto)
    {
        var r = await svc.AddStockAsync(dto);
        return r.Success
            ? StatusCode(201, r.Data)
            : BadRequest(new { message = r.Message });
    }

    // PUT /api/fuel/prices
    [HttpPut("prices")]
    public async Task<IActionResult> UpdatePrices([FromBody] UpdateFuelPricesDto dto)
    {
        var r = await svc.UpdatePricesAsync(dto);
        return r.Success
            ? Ok(r.Data)
            : BadRequest(new { message = r.Message });
    }
}