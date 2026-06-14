using static System.Net.Mime.MediaTypeNames;

namespace SpareParts.Application.DTOs.Workshops;

public record WorkshopDto(int Id, string Name, DateTime CreatedAt);
public record CreateWorkshopDto(string Name);

public record MachineDto(
    int Id,
    int WorkshopId,
    string Name,
    decimal Balance,
    int TransactionCount,
    DateTime CreatedAt
);

public record CreateMachineDto(string Name, int WorkshopId);

public record MachineTransactionDto(
    int Id,
    string TxType,
    decimal Amount,
    decimal RunningBalance,
    string? Description,
    string? Notes,
    DateTime CreatedAt
);

public record TakenPartDto(
    int PartId,
    string Name,
    int TotalTaken,
    int TotalReturned,
    int Available,
    decimal UnitPrice
);

public record CreateMachineTransactionDto(
    int MachineId,
    string TxType,               // TakeParts | ReturnParts | PaymentCash | PaymentCredit
    decimal Amount,               // for PaymentCash / PaymentCredit
    int? CustomerId,           // for PaymentCredit
    string? Notes,
    List<MachineTransactionItemDto>? Items  // for TakeParts / ReturnParts
);

public record MachineTransactionItemDto(int PartId, int Quantity, decimal UnitPrice);

public record MachineTransactionResultDto(
    int MachineId,
    string TxType,
    decimal Amount,
    decimal NewMachineBalance,
    decimal? DrawerBalance
);