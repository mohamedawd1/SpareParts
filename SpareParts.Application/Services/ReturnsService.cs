

using Microsoft.EntityFrameworkCore;
using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Returns;
using SpareParts.Application.Services.Interfaces;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;

namespace SpareParts.Application.Services;

public class ReturnsService(AppDbContext db) : IReturnsService
{
    // ── Return spare parts invoice ───────────────────────────
    public async Task<ServiceResult<SaleReturnDto>> CreateReturnAsync(CreateReturnDto dto)
    {
        var invoice = await db.SaleInvoices
            .Include(i => i.Items)
                .ThenInclude(it => it.Part)
            .Include(i => i.Customer)
            .FirstOrDefaultAsync(i => i.Id == dto.SaleInvoiceId);

        if (invoice is null)
            return ServiceResult<SaleReturnDto>.NotFound("الفاتورة غير موجودة");

        // Build items to return
        List<(SaleInvoiceItem InvItem, int ReturnQty)> returnItems = [];

        if (dto.Items == null || dto.Items.Count == 0)
        {
            // Full return — all items
            foreach (var it in invoice.Items)
                returnItems.Add((it, it.Quantity));
        }
        else
        {
            foreach (var ri in dto.Items)
            {
                var invItem = invoice.Items.FirstOrDefault(i => i.PartId == ri.PartId);
                if (invItem is null)
                    return ServiceResult<SaleReturnDto>
                        .Fail($"القطعة رقم {ri.PartId} غير موجودة في الفاتورة");

                // How much was already returned for this part on this invoice
                var alreadyReturned = await db.SaleReturnItems
                    .Include(x => x.SaleReturn)
                    .Where(x => x.SaleReturn.SaleInvoiceId == dto.SaleInvoiceId
                             && x.PartId == ri.PartId)
                    .SumAsync(x => (int?)x.Quantity) ?? 0;

                int available = invItem.Quantity - alreadyReturned;
                if (ri.Quantity > available)
                    return ServiceResult<SaleReturnDto>
                        .Fail($"لا يمكن إرجاع {ri.Quantity} من '{invItem.Part?.Name}' — المتاح للإرجاع: {available}");

                returnItems.Add((invItem, ri.Quantity));
            }
        }

        if (!returnItems.Any())
            return ServiceResult<SaleReturnDto>.Fail("لا توجد أصناف للإرجاع");

        decimal totalRefund = returnItems.Sum(x => x.ReturnQty * x.InvItem.UnitPrice);

        var drawer = await db.CashDrawer.FindAsync(1);
        if (drawer is null)
            return ServiceResult<SaleReturnDto>.Fail("الدرج غير موجود");

        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            // 1. Create return header
            var saleReturn = new SaleReturn
            {
                SaleInvoiceId = dto.SaleInvoiceId,
                ReturnType = (dto.Items == null || dto.Items.Count == 0) ? "Full" : "Partial",
                TotalRefund = totalRefund,
                Reason = dto.Reason,
                CreatedAt = DateTime.UtcNow
            };
            db.SaleReturns.Add(saleReturn);
            await db.SaveChangesAsync(); // get Id

            // 2. Return items + restore stock
            var returnItemDtos = new List<SaleReturnItemDto>();
            foreach (var (invItem, qty) in returnItems)
            {
                db.SaleReturnItems.Add(new SaleReturnItem
                {
                    SaleReturnId = saleReturn.Id,
                    PartId = invItem.PartId,
                    Quantity = qty,
                    UnitPrice = invItem.UnitPrice,
                    LineTotal = qty * invItem.UnitPrice
                });

                // Restore stock
                var part = await db.Parts.FindAsync(invItem.PartId);
                if (part is not null)
                {
                    part.Quantity += qty;
                    part.UpdatedAt = DateTime.UtcNow;
                }

                returnItemDtos.Add(new SaleReturnItemDto(
                    invItem.PartId,
                    invItem.Part?.Name ?? "—",
                    qty,
                    invItem.UnitPrice,
                    qty * invItem.UnitPrice
                ));
            }

            // 3. Update invoice totals
            invoice.TotalAmount -= totalRefund;
            if (invoice.TotalAmount < 0) invoice.TotalAmount = 0;
            invoice.PaidAmount = Math.Min(invoice.PaidAmount, invoice.TotalAmount);
            invoice.Remaining = Math.Max(0, invoice.TotalAmount - invoice.PaidAmount);

            // 4. Update customer debt for credit invoices
            if (invoice.SaleType == "Credit" && invoice.Customer is not null)
            {
                invoice.Customer.TotalDebt =
                    Math.Max(0, invoice.Customer.TotalDebt - totalRefund);
            }

            // 5. Refund from drawer
            if (totalRefund > 0)
            {
                decimal refundFromDrawer = Math.Min(totalRefund, drawer.Balance);
                drawer.Balance -= refundFromDrawer;
                drawer.UpdatedAt = DateTime.UtcNow;

                db.DrawerTransactions.Add(new DrawerTransaction
                {
                    TxType = "Withdraw",
                    Amount = refundFromDrawer,
                    BalanceAfter = drawer.Balance,
                    Note = $"مرتجع فاتورة {invoice.InvoiceNumber}",
                    SaleInvoiceId = invoice.Id,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return ServiceResult<SaleReturnDto>.Created(new SaleReturnDto(
                saleReturn.Id,
                saleReturn.SaleInvoiceId,
                invoice.InvoiceNumber,
                saleReturn.ReturnType,
                saleReturn.TotalRefund,
                saleReturn.Reason,
                saleReturn.CreatedAt,
                returnItemDtos
            ));
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return ServiceResult<SaleReturnDto>.Fail($"خطأ أثناء الإرجاع: {ex.Message}");
        }
    }

    // ── Return fuel invoice ──────────────────────────────────
    public async Task<ServiceResult<FuelReturnDto>> CreateFuelReturnAsync(CreateFuelReturnDto dto)
    {
        var fuelInv = await db.FuelInvoices.FindAsync(dto.FuelInvoiceId);
        if (fuelInv is null)
            return ServiceResult<FuelReturnDto>.NotFound("فاتورة البنزين غير موجودة");

        decimal maxReturn = fuelInv.Liters - fuelInv.RefundedLiters;
        if (dto.Liters > maxReturn)
            return ServiceResult<FuelReturnDto>
                .Fail($"لا يمكن إرجاع {dto.Liters} لتر — المتاح: {maxReturn} لتر");

        decimal refundAmount = dto.Liters * fuelInv.SellPrice;
        decimal refundProfit = dto.Liters * (fuelInv.SellPrice - fuelInv.BuyPrice);

        var fuelState = await db.FuelState.FindAsync(1);
        var drawer = await db.CashDrawer.FindAsync(1);

        if (fuelState is null || drawer is null)
            return ServiceResult<FuelReturnDto>.Fail("بيانات النظام غير موجودة");

        using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            // Restore fuel stock
            fuelState.StockLiters += dto.Liters;
            fuelState.UpdatedAt = DateTime.UtcNow;

            // Update fuel invoice
            fuelInv.RefundedLiters += dto.Liters;
            fuelInv.IsRefunded = fuelInv.RefundedLiters >= fuelInv.Liters;

            // Refund from drawer
            decimal fromDrawer = Math.Min(refundAmount, drawer.Balance);
            drawer.Balance -= fromDrawer;
            drawer.UpdatedAt = DateTime.UtcNow;

            db.DrawerTransactions.Add(new DrawerTransaction
            {
                TxType = "Withdraw",
                Amount = fromDrawer,
                BalanceAfter = drawer.Balance,
                Note = $"مرتجع بنزين فاتورة {fuelInv.InvoiceNumber} — {dto.Liters} لتر",
                CreatedAt = DateTime.UtcNow
            });

            // Log fuel return transaction
            db.FuelTransactions.Add(new FuelTransaction
            {
                TxType = "Return",
                Liters = dto.Liters,
                Amount = refundAmount,
                Profit = -refundProfit,
                BuyPrice = fuelInv.BuyPrice,
                SellPrice = fuelInv.SellPrice,
                CreatedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return ServiceResult<FuelReturnDto>.Created(new FuelReturnDto(
                fuelInv.Id,
                fuelInv.InvoiceNumber,
                dto.Liters,
                refundAmount,
                fuelState.StockLiters,
                drawer.Balance
            ));
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return ServiceResult<FuelReturnDto>.Fail($"خطأ أثناء إرجاع البنزين: {ex.Message}");
        }
    }

    public async Task<ServiceResult<List<SaleReturnDto>>> GetReturnsByInvoiceAsync(int invoiceId)
    {
        var returns = await db.SaleReturns
            .Include(r => r.Items).ThenInclude(it => it.Part)
            .Include(r => r.SaleInvoice)
            .Where(r => r.SaleInvoiceId == invoiceId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var dtos = returns.Select(r => new SaleReturnDto(
            r.Id, r.SaleInvoiceId,
            r.SaleInvoice?.InvoiceNumber ?? "—",
            r.ReturnType, r.TotalRefund, r.Reason, r.CreatedAt,
            r.Items.Select(it => new SaleReturnItemDto(
                it.PartId, it.Part?.Name ?? "—",
                it.Quantity, it.UnitPrice, it.LineTotal
            )).ToList()
        )).ToList();

        return ServiceResult<List<SaleReturnDto>>.Ok(dtos);
    }
}
