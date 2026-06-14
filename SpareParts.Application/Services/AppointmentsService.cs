using Microsoft.EntityFrameworkCore;
using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Appointments;
using SpareParts.Application.Services.Interfaces;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;

namespace SpareParts.Application.Services;

public class AppointmentsService(AppDbContext db) : IAppointmentsService
{
    // UPDATED: validates + saves ExpectedAmount
    public async Task<ServiceResult<AppointmentDto>> CreateAsync(CreateAppointmentDto dto)
    {
        var customer = await db.Customers.FindAsync(dto.CustomerId);
        if (customer is null)
            return ServiceResult<AppointmentDto>.NotFound("العميل غير موجود");

        if (dto.ExpectedAmount <= 0)
            return ServiceResult<AppointmentDto>
                .Fail("المبلغ المتوقع يجب أن يكون أكبر من صفر");

        if (dto.ExpectedAmount > customer.TotalDebt)
            return ServiceResult<AppointmentDto>
                .Fail($"المبلغ المتوقع ({dto.ExpectedAmount:F2}) أكبر من دين العميل ({customer.TotalDebt:F2})");

        var appt = new Appointment
        {
            CustomerId = dto.CustomerId,
            SaleInvoiceId = dto.SaleInvoiceId,
            AppointmentAt = dto.AppointmentAt.ToUniversalTime(),
            Status = "Pending",
            ExpectedAmount = dto.ExpectedAmount,   // NEW
            Notes = dto.Notes,
            AlertSent = false,
            CreatedAt = DateTime.UtcNow
        };

        db.Appointments.Add(appt);
        await db.SaveChangesAsync();
        return await GetByIdAsync(appt.Id);
    }

    // UPDATED: ExpectedAmount can change on reschedule
    public async Task<ServiceResult<AppointmentDto>> RescheduleAsync(
        int id, RescheduleAppointmentDto dto)
    {
        var appt = await db.Appointments
            .Include(a => a.Customer)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appt is null)
            return ServiceResult<AppointmentDto>.NotFound("الموعد غير موجود");

        if (dto.ExpectedAmount > appt.Customer.TotalDebt)
            return ServiceResult<AppointmentDto>
                .Fail($"المبلغ المتوقع أكبر من دين العميل ({appt.Customer.TotalDebt:F2})");

        appt.AppointmentAt = dto.NewAppointmentAt.ToUniversalTime();
        appt.Status = "Pending";
        appt.AlertSent = false;
        appt.ExpectedAmount = dto.ExpectedAmount;   // NEW
        if (!string.IsNullOrWhiteSpace(dto.Notes)) appt.Notes = dto.Notes;

        await db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    // All other methods (GetAllAsync, GetByIdAsync, etc.) stay the same
    // Only ToDto mapper updated to include ExpectedAmount

    public async Task<ServiceResult<List<AppointmentDto>>> GetAllAsync(string? status)
    {
        var q = db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.SaleInvoice)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && status != "all")
            q = q.Where(a => a.Status == status);

        var list = await q.OrderBy(a => a.AppointmentAt).ToListAsync();
        return ServiceResult<List<AppointmentDto>>.Ok(list.Select(ToDto).ToList());
    }

    public async Task<ServiceResult<List<AppointmentDto>>> GetOverdueAsync()
    {
        var now = DateTime.UtcNow;
        var list = await db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.SaleInvoice)
            .Where(a => a.Status == "Pending" && a.AppointmentAt < now)
            .OrderBy(a => a.AppointmentAt)
            .ToListAsync();
        return ServiceResult<List<AppointmentDto>>.Ok(list.Select(ToDto).ToList());
    }

    public async Task<ServiceResult<List<AppointmentDto>>> GetTodayAsync()
    {
        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);
        var list = await db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.SaleInvoice)
            .Where(a => a.AppointmentAt >= today &&
                        a.AppointmentAt < tomorrow &&
                        a.Status == "Pending")
            .OrderBy(a => a.AppointmentAt)
            .ToListAsync();
        return ServiceResult<List<AppointmentDto>>.Ok(list.Select(ToDto).ToList());
    }

    public async Task<ServiceResult<AppointmentDto>> GetByIdAsync(int id)
    {
        var a = await db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.SaleInvoice)
            .FirstOrDefaultAsync(a => a.Id == id);
        return a is null
            ? ServiceResult<AppointmentDto>.NotFound("الموعد غير موجود")
            : ServiceResult<AppointmentDto>.Ok(ToDto(a));
    }

    public async Task<ServiceResult<AppointmentDto>> UpdateStatusAsync(
        int id, UpdateAppointmentStatusDto dto)
    {
        var appt = await db.Appointments.FindAsync(id);
        if (appt is null) return ServiceResult<AppointmentDto>.NotFound("الموعد غير موجود");
        appt.Status = dto.Status;
        if (!string.IsNullOrWhiteSpace(dto.Notes)) appt.Notes = dto.Notes;
        await db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var appt = await db.Appointments.FindAsync(id);
        if (appt is null) return ServiceResult.NotFound("الموعد غير موجود");
        db.Appointments.Remove(appt);
        await db.SaveChangesAsync();
        return ServiceResult.OkEmpty();
    }

    public async Task<ServiceResult<List<AppointmentDto>>> GetPendingAlertsAsync()
    {
        var now = DateTime.UtcNow;
        var list = await db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.SaleInvoice)
            .Where(a => a.Status == "Pending" &&
                        a.AppointmentAt <= now &&
                        !a.AlertSent)
            .OrderBy(a => a.AppointmentAt)
            .ToListAsync();
        return ServiceResult<List<AppointmentDto>>.Ok(list.Select(ToDto).ToList());
    }

    public async Task MarkAlertSentAsync(int id)
    {
        var appt = await db.Appointments.FindAsync(id);
        if (appt is null) return;
        appt.AlertSent = true;
        await db.SaveChangesAsync();
    }

    // UPDATED mapper — includes ExpectedAmount
    private static AppointmentDto ToDto(Appointment a) => new(
        a.Id,
        a.CustomerId,
        a.Customer?.Name ?? "—",
        a.Customer?.Phone,
        a.Customer?.TotalDebt ?? 0,
        a.SaleInvoiceId,
        a.SaleInvoice?.InvoiceNumber,
        a.AppointmentAt,
        a.Status,
        a.ExpectedAmount,              // NEW
        a.Notes,
        a.AlertSent,
        a.CreatedAt,
        a.Status == "Pending" && a.AppointmentAt < DateTime.UtcNow
    );
}