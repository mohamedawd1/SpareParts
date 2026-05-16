public record CreateSaleResultDto(
    string InvoiceNumber,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal Remaining,
    decimal? DrawerBalance,
    decimal? RemainingDebt
);