using Microsoft.EntityFrameworkCore;
using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Workshops;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;

public class MachinesService(AppDbContext db) : IMachinesService
{
    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var m = await db.Machines.FindAsync(id);
        if (m is null) return ServiceResult.NotFound("المكنة غير موجودة");
        if (m.Balance != 0) return ServiceResult.Conflict("لا يمكن حذف مكنة لديها رصيد مستحق");
        db.Machines.Remove(m);
        await db.SaveChangesAsync();
        return ServiceResult.OkEmpty();
    }

    public async Task<ServiceResult<List<MachineTransactionDto>>> GetTransactionsAsync(int machineId)
    {
        var list = await db.MachineTransactions
            .Where(t => t.MachineId == machineId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new MachineTransactionDto(t.Id, t.TxType, t.Amount, t.RunningBalance, t.Description, t.Notes, t.CreatedAt))
            .ToListAsync();
        return ServiceResult<List<MachineTransactionDto>>.Ok(list);
    }

    public async Task<ServiceResult<List<TakenPartDto>>> GetTakenPartsAsync(int machineId)
    {
        // Sum taken and returned per part for this machine
        var taken = await db.MachineTransactionItems
            .Include(i => i.MachineTransaction)
            .Include(i => i.Part)
            .Where(i => i.MachineTransaction.MachineId == machineId)
            .GroupBy(i => new { i.PartId, i.Part.Name, i.UnitPrice })
            .Select(g => new
            {
                g.Key.PartId,
                g.Key.Name,
                g.Key.UnitPrice,
                TotalTaken = g.Where(i => i.MachineTransaction.TxType == "TakeParts").Sum(i => i.Quantity),
                TotalReturned = g.Where(i => i.MachineTransaction.TxType == "ReturnParts").Sum(i => i.Quantity)
            })
            .ToListAsync();

        var result = taken
            .Where(t => t.TotalTaken - t.TotalReturned > 0)
            .Select(t => new TakenPartDto(
                t.PartId, t.Name, t.TotalTaken, t.TotalReturned,
                t.TotalTaken - t.TotalReturned, t.UnitPrice))
            .ToList();

        return ServiceResult<List<TakenPartDto>>.Ok(result);
    }

    public async Task<ServiceResult<MachineTransactionResultDto>> AddTransactionAsync(CreateMachineTransactionDto dto)
    {
        var machine = await db.Machines.FindAsync(dto.MachineId);
        if (machine is null) return ServiceResult<MachineTransactionResultDto>.NotFound("المكنة غير موجودة");

        var drawer = await db.CashDrawer.FindAsync(1)!;

        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            decimal amount = 0;
            string description = string.Empty;

            if (dto.TxType is "TakeParts" or "ReturnParts")
            {
                if (dto.Items is null || dto.Items.Count == 0)
                    return ServiceResult<MachineTransactionResultDto>.Fail("أضف أصناف للمعاملة");

                var partIds = dto.Items.Select(i => i.PartId).ToList();
                var parts = await db.Parts.Where(p => partIds.Contains(p.Id)).ToListAsync();

                if (dto.TxType == "TakeParts")
                {
                    // Validate stock
                    foreach (var item in dto.Items)
                    {
                        var part = parts.FirstOrDefault(p => p.Id == item.PartId);
                        if (part is null || item.Quantity > part.Quantity)
                            return ServiceResult<MachineTransactionResultDto>
                                .Fail($"الكمية غير متاحة من '{part?.Name ?? "قطعة غير موجودة"}'");
                    }
                }

                amount = dto.Items.Sum(i => i.Quantity * i.UnitPrice);

                var machineTx = new MachineTransaction
                {
                    MachineId = dto.MachineId,
                    TxType = dto.TxType,
                    Amount = amount,
                    Notes = dto.Notes,
                    CreatedAt = DateTime.UtcNow,
                    RunningBalance = 0 // set below
                };
                db.MachineTransactions.Add(machineTx);
                await db.SaveChangesAsync();

                var descParts = new List<string>();
                foreach (var item in dto.Items)
                {
                    var part = parts.First(p => p.Id == item.PartId);
                    db.MachineTransactionItems.Add(new MachineTransactionItem
                    {
                        MachineTransactionId = machineTx.Id,
                        PartId = part.Id,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        LineTotal = item.Quantity * item.UnitPrice
                    });
                    if (dto.TxType == "TakeParts") { part.Quantity -= item.Quantity; part.UpdatedAt = DateTime.UtcNow; }
                    else if (dto.TxType == "ReturnParts") { part.Quantity += item.Quantity; part.UpdatedAt = DateTime.UtcNow; }
                    descParts.Add($"{part.Name} x{item.Quantity}");
                }
                description = string.Join("، ", descParts);

                machine.Balance += dto.TxType == "TakeParts" ? amount : -amount;
                machineTx.RunningBalance = machine.Balance;
                machineTx.Description = description;
            }
            else if (dto.TxType is "PaymentCash" or "PaymentCredit")
            {
                amount = dto.Amount;
                if (amount <= 0) return ServiceResult<MachineTransactionResultDto>.Fail("المبلغ يجب أن يكون أكبر من صفر");
                if (amount > machine.Balance) return ServiceResult<MachineTransactionResultDto>.Fail("المبلغ أكبر من الرصيد المستحق");

                if (dto.TxType == "PaymentCredit" && dto.CustomerId is null)
                    return ServiceResult<MachineTransactionResultDto>.Fail("حدد العميل للدفع الآجَل");

                machine.Balance -= amount;

                var machineTx = new MachineTransaction
                {
                    MachineId = dto.MachineId,
                    TxType = dto.TxType,
                    Amount = amount,
                    RunningBalance = machine.Balance,
                    CustomerId = dto.CustomerId,
                    Notes = dto.Notes,
                    Description = $"تحصيل {(dto.TxType == "PaymentCash" ? "كاش" : "آجَل")}",
                    CreatedAt = DateTime.UtcNow
                };
                db.MachineTransactions.Add(machineTx);
                await db.SaveChangesAsync();

                if (dto.TxType == "PaymentCash")
                {
                    drawer!.Balance += amount;
                    drawer.UpdatedAt = DateTime.UtcNow;
                    db.DrawerTransactions.Add(new DrawerTransaction
                    {
                        TxType = "MachinePayment",
                        Amount = amount,
                        BalanceAfter = drawer.Balance,
                        Note = $"تحصيل من مكنة: {machine.Name}",
                        MachineTransactionId = machineTx.Id,
                        CreatedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    // PaymentCredit → add to customer debt
                    var customer = await db.Customers.FindAsync(dto.CustomerId!.Value);
                    if (customer is not null) customer.TotalDebt += amount;
                }
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return ServiceResult<MachineTransactionResultDto>.Created(new(
                dto.MachineId, dto.TxType, amount, machine.Balance,
                dto.TxType == "PaymentCash" ? drawer?.Balance : null));
        }
        catch { await tx.RollbackAsync(); throw; }
    }
}
