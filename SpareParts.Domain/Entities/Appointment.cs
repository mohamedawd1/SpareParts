
namespace SpareParts.Domain.Entities;

public class Appointment
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int? SaleInvoiceId { get; set; }
    public DateTime AppointmentAt { get; set; }
    public string Status { get; set; } = "Pending";

    public decimal ExpectedAmount { get; set; } 
    public string? Notes { get; set; }
    public bool AlertSent { get; set; }
    public DateTime CreatedAt { get; set; }


    public Customer Customer { get; set; } = null!;
    public SaleInvoice? SaleInvoice { get; set; }
}