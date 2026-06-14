using System;
using System.Collections.Generic;
using System.Text;

namespace SpareParts.Application.DTOs.Returns
{
    public record FuelReturnDto(
    int FuelInvoiceId,
    string InvoiceNumber,
    decimal LitersReturned,
    decimal RefundAmount,
    decimal NewFuelStock,
    decimal DrawerBalance
);

    public record CreateFuelReturnDto(
        int FuelInvoiceId,
        decimal Liters,
        string? Reason
    );
}
