using Microsoft.AspNetCore.Mvc;
using SpareParts.Application.DTOs.Workshops;

[ApiController]
[Route("api/machines")]
public class MachinesController(IMachinesService svc) : ControllerBase
{
    [HttpDelete("{id}")] public async Task<IActionResult> Delete(int id) { var r = await svc.DeleteAsync(id); return r.HttpCode switch { 204 => NoContent(), 409 => Conflict(new { message = r.Message }), _ => NotFound(new { message = r.Message }) }; }
    [HttpGet("{id}/transactions")] public async Task<IActionResult> GetTx(int id) => Ok((await svc.GetTransactionsAsync(id)).Data);
    [HttpGet("{id}/taken-parts")] public async Task<IActionResult> GetTaken(int id) => Ok((await svc.GetTakenPartsAsync(id)).Data);
}

[ApiController]
[Route("api/machine-transactions")]
public class MachineTransactionsController(IMachinesService svc) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateMachineTransactionDto dto)
    {
        var r = await svc.AddTransactionAsync(dto);
        return r.HttpCode switch { 201 => StatusCode(201, r.Data), 404 => NotFound(new { message = r.Message }), 409 => Conflict(new { message = r.Message }), _ => BadRequest(new { message = r.Message }) };
    }
}

