using Microsoft.AspNetCore.Mvc;
using SpareParts.Application.DTOs.Customers;
using SpareParts.Application.Services.Interfaces;

namespace SpareParts.API.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController(ICustomersService svc) : ControllerBase
{
    // GET /api/customers
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok((await svc.GetAllAsync()).Data);

    // GET /api/customers/{id}
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var r = await svc.GetByIdAsync(id);
        return r.Success ? Ok(r.Data) : NotFound(new { message = r.Message });
    }

    // POST /api/customers
    // UPDATED: accepts OpeningBalance in body
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerDto dto)
    {
        if (dto.OpeningBalance < 0)
            return BadRequest(new { message = "الرصيد الافتتاحي لا يمكن أن يكون سالباً" });

        var r = await svc.CreateAsync(dto);
        return r.Success
            ? StatusCode(201, r.Data)
            : BadRequest(new { message = r.Message });
    }

    // PUT /api/customers/{id}
    // Note: OpeningBalance is NOT updated after creation (by design)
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

    // DELETE /api/customers/{id}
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

    // GET /api/customers/{id}/payments
    [HttpGet("{id:int}/payments")]
    public async Task<IActionResult> GetPayments(int id)
    {
        var r = await svc.GetPaymentsAsync(id);
        return r.Success ? Ok(r.Data) : NotFound(new { message = r.Message });
    }

    // POST /api/customers/{id}/payments
    [HttpPost("{id:int}/payments")]
    public async Task<IActionResult> AddPayment(
        int id, [FromBody] CreateCustomerPaymentDto dto)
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