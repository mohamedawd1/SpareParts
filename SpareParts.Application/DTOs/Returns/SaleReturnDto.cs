using System;
using System.Collections.Generic;
using System.Text;

namespace SpareParts.Application.DTOs.Returns
{

    public record ReturnItemDto(int PartId, int Quantity);

    public record CreateReturnDto(
        int SaleInvoiceId,
        string? Reason,
        List<ReturnItemDto> Items   
    );

    public record SaleReturnDto(
        int Id,
        int SaleInvoiceId,
        string InvoiceNumber,
        string ReturnType,
        decimal TotalRefund,
        string? Reason,
        DateTime CreatedAt,
        List<SaleReturnItemDto> Items
    );

    public record SaleReturnItemDto(
        int PartId,
        string PartName,
        int Quantity,
        decimal UnitPrice,
        decimal LineTotal
    );
}
