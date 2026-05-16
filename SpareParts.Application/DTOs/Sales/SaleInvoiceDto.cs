namespace SpareParts.Application.DTOs.Sales;

public record SaleInvoiceDto(
    int Id,
    string InvoiceNumber,
    int? CustomerId,
    string? CustomerName,
    string SaleType,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal Remaining,
    string? Notes,
    DateTime CreatedAt
);







