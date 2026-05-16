namespace SpareParts.Application.DTOs.Parts;

public record PartDto(
    int Id,
    string Name,
    decimal BuyPrice,
    decimal SellPrice,
    int Quantity,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

