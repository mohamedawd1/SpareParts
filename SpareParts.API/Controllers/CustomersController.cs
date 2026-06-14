using Microsoft.AspNetCore.Mvc;
using SpareParts.Application.DTOs.Customers;
using SpareParts.Application.Services.Interfaces;

namespace SpareParts.API.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController(ICustomersService svc) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok((await svc.GetAllAsync()).Data);

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var r = await svc.GetByIdAsync(id);
        return r.Success ? Ok(r.Data) : NotFound(new { message = r.Message });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerDto dto)
    {
        var r = await svc.CreateAsync(dto);
        return r.Success ? StatusCode(201, r.Data) : BadRequest(new { message = r.Message });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateCustomerDto dto)
    {
        var r = await svc.UpdateAsync(id, dto);
        return r.HttpCode switch
        {
            200 => Ok(r.Data),
            404 => NotFound(new { message = r.Message }),
            _ => BadRequest(new { message = r.Message })
        };
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await svc.DeleteAsync(id);
        return r.HttpCode switch
        {
            204 => NoContent(),
            404 => NotFound(new { message = r.Message }),
            409 => Conflict(new { message = r.Message }),
            _ => BadRequest(new { message = r.Message })
        };
    }

    [HttpGet("{id:int}/payments")]
    public async Task<IActionResult> GetPayments(int id)
    {
        var r = await svc.GetPaymentsAsync(id);
        return r.Success ? Ok(r.Data) : NotFound(new { message = r.Message });
    }

    [HttpPost("{id:int}/payments")]
    public async Task<IActionResult> AddPayment(int id, [FromBody] CreateCustomerPaymentDto dto)
    {
        var r = await svc.AddPaymentAsync(id, dto);
        return r.HttpCode switch
        {
            200 => Ok(r.Data),
            404 => NotFound(new { message = r.Message }),
            _ => BadRequest(new { message = r.Message })
        };
    }
}