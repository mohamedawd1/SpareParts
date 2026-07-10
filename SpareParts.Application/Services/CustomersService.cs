using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Customers;
using SpareParts.Application.Services.Interfaces;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;
using static System.Net.Mime.MediaTypeNames;
using Microsoft.EntityFrameworkCore;

namespace SpareParts.Application.Services;
public class CustomersService(AppDbContext db) : ICustomersService
{
    public async Task<ServiceResult<List<CustomerDto>>> GetAllAsync()
    {
        var list = await db.Customers
            .OrderBy(c => c.Name)
            .Select(c => ToDto(c))
            .ToListAsync();
        return ServiceResult<List<CustomerDto>>.Ok(list);
    }

    public async Task<ServiceResult<CustomerDto>> GetByIdAsync(int id)
    {
        var c = await db.Customers.FindAsync(id);
        return c is null
            ? ServiceResult<CustomerDto>.NotFound("العميل غير موجود")
            : ServiceResult<CustomerDto>.Ok(ToDto(c));
    }

    public async Task<ServiceResult<CustomerDto>> CreateAsync(CreateCustomerDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return ServiceResult<CustomerDto>.Fail("اسم العميل مطلوب");
        if (dto.OpeningBalance < 0)
            return ServiceResult<CustomerDto>.Fail("الرصيد الافتتاحي لا يمكن أن يكون سالباً");

        var trimmedName = dto.Name.Trim();

        // ── NEW: Fix 2 — duplicate name check (case-insensitive) ──
        var nameExists = await db.Customers
            .AnyAsync(c => c.Name.ToLower() == trimmedName.ToLower());
        if (nameExists)
            return ServiceResult<CustomerDto>.Fail("يوجد عميل آخر بنفس الاسم بالفعل");

        var customer = new Customer
        {
            Name = trimmedName,
            Phone = dto.Phone?.Trim(),
            Notes = dto.Notes?.Trim(),
            OpeningBalance = dto.OpeningBalance,
            TotalDebt = dto.OpeningBalance, // initial debt = opening balance
            CreatedAt = DateTime.UtcNow
        };

        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return ServiceResult<CustomerDto>.Created(ToDto(customer));
    }

    public async Task<ServiceResult<CustomerDto>> UpdateAsync(int id, CreateCustomerDto dto)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer is null) return ServiceResult<CustomerDto>.NotFound("العميل غير موجود");
        if (string.IsNullOrWhiteSpace(dto.Name))
            return ServiceResult<CustomerDto>.Fail("اسم العميل مطلوب");

        var trimmedName = dto.Name.Trim();

        // ── NEW: Fix 2 — duplicate name check on rename ───────────
        // (excludes the current customer's own row)
        var nameExists = await db.Customers
            .AnyAsync(c => c.Id != id && c.Name.ToLower() == trimmedName.ToLower());
        if (nameExists)
            return ServiceResult<CustomerDto>.Fail("يوجد عميل آخر بنفس الاسم بالفعل");

        customer.Name = trimmedName;
        customer.Phone = dto.Phone?.Trim();
        customer.Notes = dto.Notes?.Trim();
        // Note: OpeningBalance is NOT updated after creation (by design)
        await db.SaveChangesAsync();
        return ServiceResult<CustomerDto>.Ok(ToDto(customer));
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer is null) return ServiceResult.NotFound("العميل غير موجود");

        // Fix 1 — rule unchanged (TotalDebt IS the outstanding balance),
        // message updated to the exact requested English text.
        if (customer.TotalDebt > 0)
            return ServiceResult.Conflict(
                "Cannot delete customer because he has an outstanding balance.");

        db.Customers.Remove(customer);
        await db.SaveChangesAsync();
        return ServiceResult.OkEmpty();
    }

    public async Task<ServiceResult<List<CustomerPaymentDto>>> GetPaymentsAsync(int customerId)
    {
        var exists = await db.Customers.AnyAsync(c => c.Id == customerId);
        if (!exists) return ServiceResult<List<CustomerPaymentDto>>.NotFound("العميل غير موجود");

        var payments = await db.CustomerPayments
            .Where(p => p.CustomerId == customerId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new CustomerPaymentDto(p.Id, p.Amount, p.Notes, p.CreatedAt))
            .ToListAsync();

        return ServiceResult<List<CustomerPaymentDto>>.Ok(payments);
    }

    public async Task<ServiceResult<CustomerPaymentResultDto>> AddPaymentAsync(
        int customerId, CreateCustomerPaymentDto dto)
    {
        if (dto.Amount <= 0)
            return ServiceResult<CustomerPaymentResultDto>.Fail("المبلغ يجب أن يكون أكبر من صفر");

        var customer = await db.Customers.FindAsync(customerId);
        if (customer is null)
            return ServiceResult<CustomerPaymentResultDto>.NotFound("العميل غير موجود");
        if (dto.Amount > customer.TotalDebt)
            return ServiceResult<CustomerPaymentResultDto>
                .Fail($"المبلغ ({dto.Amount}) أكبر من الدين ({customer.TotalDebt})");

        var drawer = await db.CashDrawer.FindAsync(1)
            ?? throw new InvalidOperationException("الدرج غير موجود");

        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            db.CustomerPayments.Add(new CustomerPayment
            {
                CustomerId = customerId,
                Amount = dto.Amount,
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow
            });

            customer.TotalDebt -= dto.Amount;
            drawer.Balance += dto.Amount;
            drawer.UpdatedAt = DateTime.UtcNow;

            db.DrawerTransactions.Add(new DrawerTransaction
            {
                TxType = "CustomerPayment",
                Amount = dto.Amount,
                BalanceAfter = drawer.Balance,
                Note = $"دفعة من عميل: {customer.Name}",
                CreatedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return ServiceResult<CustomerPaymentResultDto>.Ok(
                new(customerId, dto.Amount, customer.TotalDebt, drawer.Balance));
        }
        catch { await tx.RollbackAsync(); throw; }
    }

    private static CustomerDto ToDto(Customer c) =>
        new(c.Id, c.Name, c.Phone, c.Notes, c.OpeningBalance, c.TotalDebt, c.CreatedAt);
}
