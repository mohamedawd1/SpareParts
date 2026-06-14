// ============================================================
// MODULE 4 — SUPPLIERS
// ============================================================

// ── ISuppliersService.cs ─────────────────────────────────────


// ── SuppliersService.cs ──────────────────────────────────────
using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Suppliers;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class SuppliersService(AppDbContext db) : ISuppliersService
{
    public async Task<ServiceResult<List<SupplierDto>>> GetAllAsync()
    {
        var list = await db.Suppliers.OrderBy(s => s.Name)
            .Select(s => ToDto(s)).ToListAsync();
        return ServiceResult<List<SupplierDto>>.Ok(list);
    }

    public async Task<ServiceResult<SupplierDto>> GetByIdAsync(int id)
    {
        var s = await db.Suppliers.FindAsync(id);
        return s is null
            ? ServiceResult<SupplierDto>.NotFound("المورد غير موجود")
            : ServiceResult<SupplierDto>.Ok(ToDto(s));
    }

    public async Task<ServiceResult<SupplierDto>> CreateAsync(CreateSupplierDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return ServiceResult<SupplierDto>.Fail("اسم المورد مطلوب");

        var supplier = new Supplier
        {
            Name = dto.Name.Trim(),
            Phone = dto.Phone?.Trim(),
            Notes = dto.Notes?.Trim(),
            Balance = 0,
            CreatedAt = DateTime.UtcNow
        };
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync();
        return ServiceResult<SupplierDto>.Created(ToDto(supplier));
    }

    public async Task<ServiceResult<SupplierDto>> UpdateAsync(int id, CreateSupplierDto dto)
    {
        var s = await db.Suppliers.FindAsync(id);
        if (s is null) return ServiceResult<SupplierDto>.NotFound("المورد غير موجود");
        s.Name = dto.Name.Trim(); s.Phone = dto.Phone?.Trim(); s.Notes = dto.Notes?.Trim();
        await db.SaveChangesAsync();
        return ServiceResult<SupplierDto>.Ok(ToDto(s));
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var s = await db.Suppliers.FindAsync(id);
        if (s is null) return ServiceResult.NotFound("المورد غير موجود");
        if (s.Balance > 0) return ServiceResult.Conflict("لا يمكن حذف مورد عليه رصيد مستحق");
        db.Suppliers.Remove(s);
        await db.SaveChangesAsync();
        return ServiceResult.OkEmpty();
    }

    public async Task<ServiceResult<List<SupplierTransactionDto>>> GetTransactionsAsync(int supplierId)
    {
        var list = await db.SupplierTransactions
            .Where(t => t.SupplierId == supplierId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new SupplierTransactionDto(t.Id, t.TxType, t.Amount, t.RunningBalance, t.Note, t.CreatedAt))
            .ToListAsync();
        return ServiceResult<List<SupplierTransactionDto>>.Ok(list);
    }

    public async Task<ServiceResult<SupplierTransactionResultDto>> AddTransactionAsync(CreateSupplierTransactionDto dto)
    {
        var supplier = await db.Suppliers.FindAsync(dto.SupplierId);
        if (supplier is null) return ServiceResult<SupplierTransactionResultDto>.NotFound("المورد غير موجود");

        var drawer = await db.CashDrawer.FindAsync(1)!;

        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            decimal amount = 0;

            if (dto.TxType == "Purchase")
            {
                if (dto.Items is null || dto.Items.Count == 0)
                    return ServiceResult<SupplierTransactionResultDto>.Fail("أضف أصناف للفاتورة");

                var partIds = dto.Items.Select(i => i.PartId).ToList();
                var parts = await db.Parts.Where(p => partIds.Contains(p.Id)).ToListAsync();

                amount = dto.Items.Sum(i => i.Quantity * i.UnitPrice);
                supplier.Balance += amount;

                var supplierTx = new SupplierTransaction
                {
                    SupplierId = dto.SupplierId,
                    TxType = "Purchase",
                    Amount = amount,
                    RunningBalance = supplier.Balance,
                    Note = dto.Notes,
                    CreatedAt = DateTime.UtcNow
                };
                db.SupplierTransactions.Add(supplierTx);
                await db.SaveChangesAsync();

                foreach (var item in dto.Items)
                {
                    var part = parts.First(p => p.Id == item.PartId);
                    db.SupplierPurchaseItems.Add(new SupplierPurchaseItem
                    {
                        SupplierTransactionId = supplierTx.Id,
                        PartId = part.Id,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice
                    });
                    // Restock: add quantity and update buy price
                    part.Quantity += item.Quantity;
                    part.BuyPrice = item.UnitPrice;
                    part.UpdatedAt = DateTime.UtcNow;
                }
            }
            else if (dto.TxType == "Payment")
            {
                amount = dto.Amount;
                if (amount <= 0) return ServiceResult<SupplierTransactionResultDto>.Fail("المبلغ يجب أن يكون أكبر من صفر");
                if (amount > supplier.Balance)
                    return ServiceResult<SupplierTransactionResultDto>.Fail("المبلغ أكبر من الرصيد المستحق");
                if (drawer!.Balance < amount)
                    return ServiceResult<SupplierTransactionResultDto>.Fail("رصيد الدرج غير كافٍ");

                supplier.Balance -= amount;
                drawer.Balance -= amount;
                drawer.UpdatedAt = DateTime.UtcNow;

                var supplierTx = new SupplierTransaction
                {
                    SupplierId = dto.SupplierId,
                    TxType = "Payment",
                    Amount = amount,
                    RunningBalance = supplier.Balance,
                    Note = dto.Notes,
                    CreatedAt = DateTime.UtcNow
                };
                db.SupplierTransactions.Add(supplierTx);
                await db.SaveChangesAsync();

                db.DrawerTransactions.Add(new DrawerTransaction
                {
                    TxType = "SupplierPayment",
                    Amount = amount,
                    BalanceAfter = drawer.Balance,
                    Note = $"دفع للمورد: {supplier.Name}",
                    SupplierTransactionId = supplierTx.Id,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return ServiceResult<SupplierTransactionResultDto>.Created(new(
                dto.SupplierId, dto.TxType, amount, supplier.Balance,
                dto.TxType == "Payment" ? drawer?.Balance : null));
        }
        catch { await tx.RollbackAsync(); throw; }
    }

    private static SupplierDto ToDto(Supplier s) =>
        new(s.Id, s.Name, s.Phone, s.Notes, s.Balance, s.CreatedAt);
}


// ============================================================
// MODULE 5 — WORKSHOPS & MACHINES
// ============================================================






// ── Controllers ──────────────────────────────────────────────

// ============================================================
// MODULE 6 — DRAWER
// ============================================================





// ============================================================
// MODULE 7 — FUEL
// ============================================================


