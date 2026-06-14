using static System.Net.Mime.MediaTypeNames;

namespace SpareParts.Application.DTOs.Suppliers;

public record SupplierDto(
    int Id,
    string Name,
    string? Phone,
    string? Notes,
    decimal Balance,
    DateTime CreatedAt
);

public record CreateSupplierDto(string Name, string? Phone, string? Notes);
public record UpdateSupplierDto(int Id, string Name, string? Phone, string? Notes);

public record SupplierTransactionDto(
    int Id,
    string TxType,
    decimal Amount,
    decimal RunningBalance,
    string? Note,
    DateTime CreatedAt
);

public record CreateSupplierTransactionDto(
    int SupplierId,
    string TxType,               // Purchase | Payment
    decimal Amount,               // used for Payment
    string? Notes,
    List<SupplierPurchaseItemDto>? Items  // used for Purchase
);

public record SupplierPurchaseItemDto(int PartId, int Quantity, decimal UnitPrice);

public record SupplierTransactionResultDto(
    int SupplierId,
    string TxType,
    decimal Amount,
    decimal NewSupplierBalance,
    decimal? DrawerBalance
);
