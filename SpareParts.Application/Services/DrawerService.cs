using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Drawer;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class DrawerService(AppDbContext db) : IDrawerService
{
    public async Task<ServiceResult<DrawerBalanceDto>> GetBalanceAsync()
    {
        var d = await db.CashDrawer.FindAsync(1);
        return ServiceResult<DrawerBalanceDto>.Ok(new(d!.Balance, d.UpdatedAt));
    }

    public async Task<ServiceResult<List<DrawerTransactionDto>>> GetTransactionsAsync(string? type)
    {
        var q = db.DrawerTransactions.AsQueryable();
        if (!string.IsNullOrEmpty(type)) q = q.Where(t => t.TxType == type);
        var list = await q.OrderByDescending(t => t.CreatedAt)
            .Select(t => new DrawerTransactionDto(t.Id, t.TxType, t.Amount, t.BalanceAfter, t.Note, t.CreatedAt))
            .ToListAsync();
        return ServiceResult<List<DrawerTransactionDto>>.Ok(list);
    }

    public async Task<ServiceResult<CreateDrawerTransactionResultDto>> AddManualTransactionAsync(CreateDrawerTransactionDto dto)
    {
        if (dto.Amount <= 0) return ServiceResult<CreateDrawerTransactionResultDto>.Fail("المبلغ يجب أن يكون أكبر من صفر");
        if (dto.TxType != "Deposit" && dto.TxType != "Withdraw")
            return ServiceResult<CreateDrawerTransactionResultDto>.Fail("نوع غير صحيح: Deposit أو Withdraw فقط");

        var drawer = await db.CashDrawer.FindAsync(1)!;
        if (dto.TxType == "Withdraw" && dto.Amount > drawer!.Balance)
            return ServiceResult<CreateDrawerTransactionResultDto>.Fail("رصيد الدرج غير كافٍ للسحب");

        drawer!.Balance += dto.TxType == "Deposit" ? dto.Amount : -dto.Amount;
        drawer.UpdatedAt = DateTime.UtcNow;

        db.DrawerTransactions.Add(new DrawerTransaction
        {
            TxType = dto.TxType,
            Amount = dto.Amount,
            BalanceAfter = drawer.Balance,
            Note = dto.Note,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return ServiceResult<CreateDrawerTransactionResultDto>.Created(new(dto.TxType, dto.Amount, drawer.Balance));
    }
}
