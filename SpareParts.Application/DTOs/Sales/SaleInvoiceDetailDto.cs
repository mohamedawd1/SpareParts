using System;
using System.Collections.Generic;
using System.Text;

namespace SpareParts.Application.DTOs.Sales
{
    public record SaleInvoiceDetailDto(
    int Id,
    string InvoiceNumber,
    string SaleType,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal Remaining,
    string? Notes,
    DateTime CreatedAt,
    CustomerSummaryDto? Customer,
    List<SaleInvoiceItemDto> Items
);
}
