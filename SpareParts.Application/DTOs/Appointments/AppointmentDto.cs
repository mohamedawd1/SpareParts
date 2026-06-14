
// ============================================================
// DTOs — Appointments
// ============================================================
namespace SpareParts.Application.DTOs.Appointments;

public record AppointmentDto(
    int Id,
    int CustomerId,
    string CustomerName,
    string? CustomerPhone,
    decimal CustomerDebt,
    int? SaleInvoiceId,
    string? InvoiceNumber,
    DateTime AppointmentAt,
    string Status,
    decimal ExpectedAmount,   // NEW
    string? Notes,
    bool AlertSent,
    DateTime CreatedAt,
    bool IsOverdue
);
public record CreateAppointmentDto(
    int CustomerId,
    int? SaleInvoiceId,
    DateTime AppointmentAt,
    decimal ExpectedAmount,   // NEW — validated > 0 and ≤ TotalDebt
    string? Notes
);

public record UpdateAppointmentStatusDto(
    string  Status,   // Completed | NoShow | Rescheduled
    string? Notes
);

public record RescheduleAppointmentDto(
    DateTime NewAppointmentAt,
    decimal ExpectedAmount,   // NEW — can be updated on reschedule
    string? Notes
);