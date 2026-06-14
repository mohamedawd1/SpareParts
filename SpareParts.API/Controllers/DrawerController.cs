using Microsoft.AspNetCore.Mvc;
using SpareParts.Application.DTOs.Drawer;

[ApiController]
[Route("api/drawer")]
public class DrawerController(IDrawerService svc) : ControllerBase
{
    [HttpGet("balance")] public async Task<IActionResult> Balance() => Ok((await svc.GetBalanceAsync()).Data);
    [HttpGet("transactions")] public async Task<IActionResult> Transactions([FromQuery] string? type) => Ok((await svc.GetTransactionsAsync(type)).Data);
    [HttpPost("transactions")] public async Task<IActionResult> AddManual([FromBody] CreateDrawerTransactionDto dto) { var r = await svc.AddManualTransactionAsync(dto); return r.Success ? StatusCode(201, r.Data) : BadRequest(new { message = r.Message }); }
}
