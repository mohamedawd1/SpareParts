using Microsoft.AspNetCore.Mvc;
using SpareParts.Application.DTOs.Parts;
using SpareParts.Application.Services.Interfaces;

namespace SpareParts.API.Controllers;

[ApiController]
[Route("api/parts")]
public class PartsController(IPartsService svc) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result = await svc.GetAllAsync();
        return Ok(result.Data);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await svc.GetByIdAsync(id);
        return result.Success
            ? Ok(result.Data)
            : NotFound(new { message = result.Message });
    }

    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStock([FromQuery] int threshold = 5)
    {
        var result = await svc.GetLowStockAsync(threshold);
        return Ok(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePartDto dto)
    {
        var result = await svc.CreateAsync(dto);
        return result.Success
            ? StatusCode(201, result.Data)
            : BadRequest(new { message = result.Message });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePartDto dto)
    {
        if (id != dto.Id)
            return BadRequest(new { message = "ID غير متطابق" });

        var result = await svc.UpdateAsync(dto);
        return result.HttpCode switch
        {
            200 => Ok(result.Data),
            404 => NotFound(new { message = result.Message }),
            _ => BadRequest(new { message = result.Message })
        };
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await svc.DeleteAsync(id);
        return result.HttpCode switch
        {
            204 => NoContent(),
            404 => NotFound(new { message = result.Message }),
            409 => Conflict(new { message = result.Message }),
            _ => BadRequest(new { message = result.Message })
        };
    }
}