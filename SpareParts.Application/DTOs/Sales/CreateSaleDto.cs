using System;
using System.Collections.Generic;
using System.Text;

namespace SpareParts.Application.DTOs.Sales
{
    public record CreateSaleDto(
    int? CustomerId,
    string SaleType,
    decimal PaidAmount,
    string? Notes,
    List<CreateSaleItemDto> Items
);

}
