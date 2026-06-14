using Microsoft.AspNetCore.Mvc;
using SpareParts.Application.DTOs.Workshops;

[ApiController]
[Route("api/workshops")]
public class WorkshopsController(IWorkshopsService svc) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetAll() => Ok((await svc.GetAllAsync()).Data);
    [HttpPost] public async Task<IActionResult> Create([FromBody] CreateWorkshopDto dto) { var r = await svc.CreateAsync(dto); return r.Success ? StatusCode(201, r.Data) : BadRequest(new { message = r.Message }); }
    [HttpDelete("{id}")] public async Task<IActionResult> Delete(int id) { var r = await svc.DeleteAsync(id); return r.HttpCode switch { 204 => NoContent(), 409 => Conflict(new { message = r.Message }), _ => NotFound(new { message = r.Message }) }; }
    [HttpGet("{id}/machines")] public async Task<IActionResult> GetMachines(int id) => Ok((await svc.GetMachinesAsync(id)).Data);
    [HttpPost("{id}/machines")] public async Task<IActionResult> AddMachine(int id, [FromBody] CreateMachineDto dto) { var r = await svc.AddMachineAsync(id, dto); return r.Success ? StatusCode(201, r.Data) : BadRequest(new { message = r.Message }); }
}

