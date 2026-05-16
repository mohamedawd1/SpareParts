public record CustomerPaymentDto(
    int Id,
    decimal Amount,
    string? Notes,
    DateTime CreatedAt
);