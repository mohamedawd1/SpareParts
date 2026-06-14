using Microsoft.AspNetCore.Mvc;
using SpareParts.Application.DTOs.Sales;
using SpareParts.Application.Services.Interfaces;

namespace SpareParts.API.Controllers;

[ApiController]
[Route("api/sales")]
public class SalesController(ISalesService svc) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] string? saleType,
        [FromQuery] int? customerId)
    {
        var r = await svc.GetAllAsync(from, to, saleType, customerId);
        return Ok(r.Data);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var r = await svc.GetByIdAsync(id);
        return r.Success ? Ok(r.Data) : NotFound(new { message = r.Message });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSaleDto dto)
    {
        var r = await svc.CreateAsync(dto);
        return r.HttpCode switch
        {
            201 => StatusCode(201, r.Data),
            404 => NotFound(new { message = r.Message }),
            _ => BadRequest(new { message = r.Message })
        };
    }
}