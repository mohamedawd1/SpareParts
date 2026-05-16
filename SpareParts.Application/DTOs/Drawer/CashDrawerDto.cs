namespace SpareParts.Application.DTOs.Drawer;

public record DrawerBalanceDto(decimal Balance, DateTime UpdatedAt);

public record DrawerTransactionDto(
    int Id,
    string TxType,
    decimal Amount,
    decimal BalanceAfter,
    string? Note,
    DateTime CreatedAt
);

public record CreateDrawerTransactionDto(
    string TxType,    // Deposit | Withdraw
    decimal Amount,
    string? Note
);

public record CreateDrawerTransactionResultDto(
    string TxType,
    decimal Amount,
    decimal NewBalance
);

