using Microsoft.EntityFrameworkCore;
using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Fuel;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;

public class FuelService(AppDbContext db) : IFuelService
{
    public async Task<ServiceResult<FuelStateDto>> GetStateAsync()
    {
        var state = await db.FuelState.FindAsync(1)
            ?? throw new InvalidOperationException("FuelState not found");
        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        var dailySales = await db.FuelInvoices
            .Where(f => f.CreatedAt >= today && f.CreatedAt < tomorrow && !f.IsRefunded)
            .SumAsync(f => (decimal?)f.Amount) ?? 0;

        var dailyProfit = await db.FuelInvoices
            .Where(f => f.CreatedAt >= today && f.CreatedAt < tomorrow && !f.IsRefunded)
            .SumAsync(f => (decimal?)f.Profit) ?? 0;

        return ServiceResult<FuelStateDto>.Ok(new(
            state.StockLiters, state.BuyPrice, state.SellPrice,
            dailySales, dailyProfit, state.UpdatedAt));
    }

    public async Task<ServiceResult<List<FuelSaleDto>>> GetSalesAsync(
        DateTime? from, DateTime? to)
    {
        var q = db.FuelTransactions.Where(t => t.TxType == "Sale");
        if (from.HasValue) q = q.Where(t => t.CreatedAt >= from.Value);
        if (to.HasValue) q = q.Where(t => t.CreatedAt <= to.Value.AddDays(1));

        var list = await q.OrderByDescending(t => t.CreatedAt)
            .Select(t => new FuelSaleDto(
                t.Id, t.Liters, t.Amount, t.Profit,
                t.BuyPrice, t.SellPrice, t.CreatedAt))
            .ToListAsync();

        return ServiceResult<List<FuelSaleDto>>.Ok(list);
    }

    public async Task<ServiceResult<List<FuelInvoiceDto>>> GetInvoicesAsync(
        DateTime? from, DateTime? to)
    {
        var q = db.FuelInvoices.Include(f => f.Customer).AsQueryable();
        if (from.HasValue) q = q.Where(f => f.CreatedAt >= from.Value);
        if (to.HasValue) q = q.Where(f => f.CreatedAt <= to.Value.AddDays(1));

        var list = await q.OrderByDescending(f => f.CreatedAt)
            .Select(f => ToFuelInvoiceDto(f))
            .ToListAsync();

        return ServiceResult<List<FuelInvoiceDto>>.Ok(list);
    }

    // UPDATED: supports Cash and Credit
    public async Task<ServiceResult<CreateFuelSaleResultDto>> SellAsync(CreateFuelSaleDto dto)
    {
        // Validate
        if (dto.SaleType == "Credit" && dto.CustomerId is null)
            return ServiceResult<CreateFuelSaleResultDto>
                .Fail("البيع الآجَل يتطلب اختيار عميل");

        var state = await db.FuelState.FindAsync(1);
        if (state is null)
            return ServiceResult<CreateFuelSaleResultDto>.Fail("بيانات البنزين غير موجودة");
        if (dto.Liters > state.StockLiters)
            return ServiceResult<CreateFuelSaleResultDto>.Fail("رصيد البنزين غير كافٍ");

        var drawer = await db.CashDrawer.FindAsync(1);
        if (drawer is null)
            return ServiceResult<CreateFuelSaleResultDto>.Fail("الدرج غير موجود");

        Customer? customer = null;
        if (dto.CustomerId.HasValue)
        {
            customer = await db.Customers.FindAsync(dto.CustomerId.Value);
            if (customer is null)
                return ServiceResult<CreateFuelSaleResultDto>.NotFound("العميل غير موجود");
        }

        decimal profit = (state.SellPrice - state.BuyPrice) * dto.Liters;

        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            // Generate invoice number
            int year = DateTime.UtcNow.Year;
            int count = await db.FuelInvoices.CountAsync(f => f.CreatedAt.Year == year);
            string invNum = $"FUEL-{year}-{(count + 1):D5}";

            // Create fuel invoice
            var fuelInv = new FuelInvoice
            {
                InvoiceNumber = invNum,
                Liters = dto.Liters,
                Amount = dto.Amount,
                Profit = profit,
                BuyPrice = state.BuyPrice,
                SellPrice = state.SellPrice,
                SaleType = dto.SaleType,    // NEW
                CustomerId = dto.CustomerId,   // NEW
                RefundedLiters = 0,
                IsRefunded = false,
                CreatedAt = DateTime.UtcNow
            };
            db.FuelInvoices.Add(fuelInv);

            // Deduct stock
            state.StockLiters -= dto.Liters;
            if (state.StockLiters < 0) state.StockLiters = 0;
            state.UpdatedAt = DateTime.UtcNow;

            // Raw fuel transaction log
            db.FuelTransactions.Add(new FuelTransaction
            {
                TxType = "Sale",
                Liters = dto.Liters,
                Amount = dto.Amount,
                Profit = profit,
                BuyPrice = state.BuyPrice,
                SellPrice = state.SellPrice,
                CreatedAt = DateTime.UtcNow
            });

            decimal? drawerBalance = null;
            decimal? customerDebtLeft = null;

            if (dto.SaleType == "Cash")
            {
                // Cash: add to drawer
                drawer.Balance += dto.Amount;
                drawer.UpdatedAt = DateTime.UtcNow;

                db.DrawerTransactions.Add(new DrawerTransaction
                {
                    TxType = "FuelSale",
                    Amount = dto.Amount,
                    BalanceAfter = drawer.Balance,
                    Note = $"بيع بنزين كاش {dto.Liters:F2} لتر — {invNum}",
                    CreatedAt = DateTime.UtcNow
                });

                drawerBalance = drawer.Balance;
            }
            else // Credit
            {
                // Credit: add to customer debt
                customer!.TotalDebt += dto.Amount;
                customerDebtLeft = customer.TotalDebt;
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return ServiceResult<CreateFuelSaleResultDto>.Created(new(
                dto.Liters, dto.Amount, profit,
                state.StockLiters, drawerBalance,
                customerDebtLeft, invNum));
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return ServiceResult<CreateFuelSaleResultDto>.Fail($"خطأ: {ex.Message}");
        }
    }

    public async Task<ServiceResult<AddFuelStockResultDto>> AddStockAsync(AddFuelStockDto dto)
    {
        var state = await db.FuelState.FindAsync(1)!;
        state!.StockLiters += dto.Liters;
        state.UpdatedAt = DateTime.UtcNow;
        db.FuelTransactions.Add(new FuelTransaction
        {
            TxType = "StockAdd",
            Liters = dto.Liters,
            Amount = dto.Amount,
            BuyPrice = state.BuyPrice,
            SellPrice = state.SellPrice,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return ServiceResult<AddFuelStockResultDto>.Created(
            new(dto.Liters, state.StockLiters, dto.Amount));
    }
    public async Task<ServiceResult<FuelInvoiceDto>> GetInvoiceByIdAsync(int id)
    {
        var inv = await db.FuelInvoices
            .Include(f => f.Customer)
            .FirstOrDefaultAsync(f => f.Id == id);
        return inv is null
            ? ServiceResult<FuelInvoiceDto>.NotFound("فاتورة البنزين غير موجودة")
            : ServiceResult<FuelInvoiceDto>.Ok(ToFuelInvoiceDto(inv));
    }
    public async Task<ServiceResult<FuelState>> UpdatePricesAsync(UpdateFuelPricesDto dto)
    {
        if (dto.SellPrice <= dto.BuyPrice)
            return ServiceResult<FuelState>.Fail("سعر البيع يجب أن يكون أكبر من سعر الشراء");
        var state = await db.FuelState.FindAsync(1)!;
        state!.BuyPrice = dto.BuyPrice;
        state.SellPrice = dto.SellPrice;
        state.UpdatedAt = DateTime.UtcNow;
        db.FuelTransactions.Add(new FuelTransaction
        {
            TxType = "PriceUpdate",
            BuyPrice = dto.BuyPrice,
            SellPrice = dto.SellPrice,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return ServiceResult<FuelState>.Ok(state);
    }

    private static FuelInvoiceDto ToFuelInvoiceDto(FuelInvoice f) => new(
        f.Id, f.InvoiceNumber, f.Liters, f.Amount, f.Profit,
        f.BuyPrice, f.SellPrice, f.SaleType, f.CustomerId,
        f.Customer?.Name, f.IsRefunded, f.RefundedLiters, f.CreatedAt);
}


public record CreateFuelSaleDto : IEquatable<CreateFuelSaleDto>
{
  public decimal Amount { get; init; }
  public decimal Liters { get; init; }

  // "Cash" or "Credit"
  public string SaleType { get; init; } = "Cash";

  // nullable for cash sales; required for credit sales
  public int? CustomerId { get; init; }
}

