public record CustomerPaymentResultDto(
    int CustomerId,
    decimal AmountPaid,
    decimal RemainingDebt,
    decimal DrawerBalance
);
