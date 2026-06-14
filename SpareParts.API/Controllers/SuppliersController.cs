// ── SuppliersController.cs ───────────────────────────────────
using Microsoft.AspNetCore.Mvc;
using SpareParts.Application.DTOs.Suppliers;

[ApiController]
[Route("api/suppliers")]
public class SuppliersController(ISuppliersService svc) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetAll() => Ok((await svc.GetAllAsync()).Data);
    [HttpGet("{id}")] public async Task<IActionResult> GetById(int id) { var r = await svc.GetByIdAsync(id); return r.Success ? Ok(r.Data) : NotFound(new { message = r.Message }); }
    [HttpPost] public async Task<IActionResult> Create([FromBody] CreateSupplierDto dto) { var r = await svc.CreateAsync(dto); return r.Success ? StatusCode(201, r.Data) : BadRequest(new { message = r.Message }); }
    [HttpPut("{id}")] public async Task<IActionResult> Update(int id, [FromBody] CreateSupplierDto dto) { var r = await svc.UpdateAsync(id, dto); return r.HttpCode == 200 ? Ok(r.Data) : NotFound(new { message = r.Message }); }
    [HttpDelete("{id}")] public async Task<IActionResult> Delete(int id) { var r = await svc.DeleteAsync(id); return r.HttpCode switch { 204 => NoContent(), 409 => Conflict(new { message = r.Message }), _ => NotFound(new { message = r.Message }) }; }
    [HttpGet("{id}/transactions")] public async Task<IActionResult> GetTx(int id) => Ok((await svc.GetTransactionsAsync(id)).Data);
}

[ApiController]
[Route("api/supplier-transactions")]
public class SupplierTransactionsController(ISuppliersService svc) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSupplierTransactionDto dto)
    {
        var r = await svc.AddTransactionAsync(dto);
        return r.HttpCode switch { 201 => StatusCode(201, r.Data), 404 => NotFound(new { message = r.Message }), _ => BadRequest(new { message = r.Message }) };
    }
}

