 //============================================================
using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Appointments;

namespace SpareParts.Application.Services.Interfaces;

public interface IAppointmentsService
{
    Task<ServiceResult<List<AppointmentDto>>> GetAllAsync(string? status);
    Task<ServiceResult<List<AppointmentDto>>> GetOverdueAsync();
    Task<ServiceResult<List<AppointmentDto>>> GetTodayAsync();
    Task<ServiceResult<AppointmentDto>>       GetByIdAsync(int id);
    Task<ServiceResult<AppointmentDto>>       CreateAsync(CreateAppointmentDto dto);
    Task<ServiceResult<AppointmentDto>>       UpdateStatusAsync(int id, UpdateAppointmentStatusDto dto);
    Task<ServiceResult<AppointmentDto>>       RescheduleAsync(int id, RescheduleAppointmentDto dto);
    Task<ServiceResult>                       DeleteAsync(int id);
    Task<ServiceResult<List<AppointmentDto>>> GetPendingAlertsAsync(); // for polling
    Task                                      MarkAlertSentAsync(int id);
}