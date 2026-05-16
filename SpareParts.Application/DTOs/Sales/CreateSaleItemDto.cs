using System;
using System.Collections.Generic;
using System.Text;

namespace SpareParts.Application.DTOs.Sales
{
    public record CreateSaleItemDto(int PartId, int Quantity, decimal UnitPrice);
}
