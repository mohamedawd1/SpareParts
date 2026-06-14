namespace SpareParts.Application.DTOs.Customers;

public record CustomerDto(
    int Id,
    string Name,
    string? Phone,
    string? Notes,
     decimal OpeningBalance,
    decimal TotalDebt,
    DateTime CreatedAt
);






