public record CreateCustomerDto(string Name, string? Phone, string? Notes, decimal OpeningBalance = 0m);
