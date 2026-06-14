// ============================================================
// SpareParts.API/Controllers/AppointmentsController.cs
// ============================================================
using Microsoft.AspNetCore.Mvc;
using SpareParts.Application.DTOs.Appointments;
using SpareParts.Application.Services.Interfaces;

namespace SpareParts.API.Controllers;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController(IAppointmentsService svc) : ControllerBase
{
    // GET /api/appointments?status=Pending
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status)
        => Ok((await svc.GetAllAsync(status)).Data);

    // GET /api/appointments/today
    [HttpGet("today")]
    public async Task<IActionResult> GetToday()
        => Ok((await svc.GetTodayAsync()).Data);

    // GET /api/appointments/overdue
    [HttpGet("overdue")]
    public async Task<IActionResult> GetOverdue()
        => Ok((await svc.GetOverdueAsync()).Data);

    // GET /api/appointments/pending-alerts
    // Frontend polls this every 60 seconds
    [HttpGet("pending-alerts")]
    public async Task<IActionResult> GetPendingAlerts()
        => Ok((await svc.GetPendingAlertsAsync()).Data);

    // GET /api/appointments/{id}
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var r = await svc.GetByIdAsync(id);
        return r.Success ? Ok(r.Data) : NotFound(new { message = r.Message });
    }

    // POST /api/appointments
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAppointmentDto dto)
    {
        var r = await svc.CreateAsync(dto);
        return r.Success
            ? StatusCode(201, r.Data)
            : BadRequest(new { message = r.Message });
    }

    // PUT /api/appointments/{id}/status
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id, [FromBody] UpdateAppointmentStatusDto dto)
    {
        var r = await svc.UpdateStatusAsync(id, dto);
        return r.HttpCode switch {
            200 => Ok(r.Data),
            404 => NotFound(new { message = r.Message }),
            _   => BadRequest(new { message = r.Message })
        };
    }

    // PUT /api/appointments/{id}/reschedule
    [HttpPut("{id:int}/reschedule")]
    public async Task<IActionResult> Reschedule(
        int id, [FromBody] RescheduleAppointmentDto dto)
    {
        var r = await svc.RescheduleAsync(id, dto);
        return r.HttpCode switch {
            200 => Ok(r.Data),
            404 => NotFound(new { message = r.Message }),
            _   => BadRequest(new { message = r.Message })
        };
    }

    // POST /api/appointments/{id}/mark-alert-sent
    [HttpPost("{id:int}/mark-alert-sent")]
    public async Task<IActionResult> MarkAlertSent(int id)
    {
        await svc.MarkAlertSentAsync(id);
        return Ok();
    }

    // DELETE /api/appointments/{id}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await svc.DeleteAsync(id);
        return r.HttpCode switch {
            204 => NoContent(),
            404 => NotFound(new { message = r.Message }),
            _   => BadRequest(new { message = r.Message })
        };
    }
}