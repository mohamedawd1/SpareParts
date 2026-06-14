// ============================================================
// ISalesService.cs
// ============================================================



// ============================================================
// SalesService.cs
// ============================================================
using Microsoft.EntityFrameworkCore;
using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Sales;
using SpareParts.Application.Services.Interfaces;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;

namespace SpareParts.Application.Services;

public class SalesService(AppDbContext db) : ISalesService
{
    // ── GET ALL ──────────────────────────────────────────────
    public async Task<ServiceResult<List<SaleInvoiceDto>>> GetAllAsync(
        DateTime? from, DateTime? to, string? saleType, int? customerId)
    {
        var q = db.SaleInvoices
            .Include(i => i.Customer)
            .AsQueryable();

        if (from.HasValue) q = q.Where(i => i.CreatedAt >= from.Value);
        if (to.HasValue) q = q.Where(i => i.CreatedAt <= to.Value.AddDays(1));
        if (!string.IsNullOrEmpty(saleType)) q = q.Where(i => i.SaleType == saleType);
        if (customerId.HasValue) q = q.Where(i => i.CustomerId == customerId);

        var list = await q
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new SaleInvoiceDto(
                i.Id, i.InvoiceNumber, i.CustomerId,
                i.Customer != null ? i.Customer.Name : null,
                i.SaleType, i.TotalAmount, i.PaidAmount,
                i.Remaining, i.Notes, i.CreatedAt))
            .ToListAsync();

        return ServiceResult<List<SaleInvoiceDto>>.Ok(list);
    }

    // ── GET BY ID ────────────────────────────────────────────
    public async Task<ServiceResult<SaleInvoiceDetailDto>> GetByIdAsync(int id)
    {
        var inv = await db.SaleInvoices
            .Include(i => i.Customer)
            .Include(i => i.Items).ThenInclude(it => it.Part)
            .Include(i => i.Items).ThenInclude(it => it.Machine) // ensure Machine is loaded
            .FirstOrDefaultAsync(i => i.Id == id);

        if (inv is null)
            return ServiceResult<SaleInvoiceDetailDto>.NotFound("الفاتورة غير موجودة");

        var dto = new SaleInvoiceDetailDto(
            inv.Id, inv.InvoiceNumber, inv.SaleType,
            inv.TotalAmount, inv.PaidAmount, inv.Remaining,
            inv.Notes, inv.CreatedAt,
            inv.Customer != null ? new CustomerSummaryDto(inv.Customer.Id, inv.Customer.Name) : null,
            inv.Items.Select(it => new SpareParts.Application.DTOs.Sales.SaleInvoiceItemDto(
                it.PartId,
                it.Part?.Name ?? string.Empty,
                it.Quantity,
                it.UnitPrice,
                it.BuyPriceAtSale,
                it.LineTotal,
                it.PartSource,
                it.MachineId,
                it.Machine != null ? it.Machine.Name : null
            )).ToList()
        );

        return ServiceResult<SaleInvoiceDetailDto>.Ok(dto);
    }

    // ── CREATE SALE ──────────────────────────────────────────
public async Task<ServiceResult<CreateSaleResultDto>> CreateAsync(CreateSaleDto dto)
{
    if (dto.Items is null || dto.Items.Count == 0)
        return ServiceResult<CreateSaleResultDto>.Fail("الفاتورة لا تحتوي على أصناف");

    if (dto.SaleType == "Credit" && dto.CustomerId is null)
        return ServiceResult<CreateSaleResultDto>.Fail("البيع الآجل يتطلب اختيار عميل");

    var partIds = dto.Items.Select(i => i.PartId).Distinct().ToList();
    var parts   = await db.Parts.Where(p => partIds.Contains(p.Id)).ToListAsync();

    // ── Validate stock only for Stock-source items ────────────
    foreach (var item in dto.Items)
    {
        var part = parts.FirstOrDefault(p => p.Id == item.PartId);
        if (part is null)
            return ServiceResult<CreateSaleResultDto>
                .Fail($"القطعة رقم {item.PartId} غير موجودة");

        if (item.UnitPrice < 0)
            return ServiceResult<CreateSaleResultDto>
                .Fail("سعر البيع لا يمكن أن يكون سالباً");

        // Only check stock for Stock-source items
        if (item.PartSource == "Stock" && item.Quantity > part.Quantity)
            return ServiceResult<CreateSaleResultDto>
                .Fail($"الكمية المطلوبة من '{part.Name}' ({item.Quantity}) أكبر من المتاح ({part.Quantity})");

        // Workshop source: validate machine exists + has enough taken parts
        if (item.PartSource == "Workshop")
        {
            if (item.MachineId is null)
                return ServiceResult<CreateSaleResultDto>
                    .Fail($"يجب تحديد المكنة للقطعة من مصدر الورشة: {part.Name}");

            var machine = await db.Machines.FindAsync(item.MachineId.Value);
            if (machine is null)
                return ServiceResult<CreateSaleResultDto>
                    .Fail($"المكنة غير موجودة للقطعة: {part.Name}");
        }
    }

    Customer? customer = null;
    if (dto.CustomerId.HasValue)
    {
        customer = await db.Customers.FindAsync(dto.CustomerId.Value);
        if (customer is null)
            return ServiceResult<CreateSaleResultDto>.NotFound("العميل غير موجود");
    }

    var drawer = await db.CashDrawer.FindAsync(1)
        ?? throw new InvalidOperationException("الدرج غير موجود");

    using var tx = await db.Database.BeginTransactionAsync();
    try
    {
        decimal total = dto.Items.Sum(i => i.Quantity * i.UnitPrice);
        decimal paid  = dto.SaleType == "Cash" ? total : Math.Min(dto.PaidAmount, total);
        decimal remaining = total - paid;

        string invoiceNumber = await GenerateInvoiceNumberAsync();

        var invoice = new SaleInvoice
        {
            InvoiceNumber = invoiceNumber,
            CustomerId    = dto.CustomerId,
            SaleType      = dto.SaleType,
            TotalAmount   = total,
            PaidAmount    = paid,
            Remaining     = remaining,
            Notes         = dto.Notes,
            CreatedAt     = DateTime.UtcNow
        };
        db.SaleInvoices.Add(invoice);
        await db.SaveChangesAsync();

        // ── Process each item by source ───────────────────────
        foreach (var item in dto.Items)
        {
            var part = parts.First(p => p.Id == item.PartId);

            db.SaleInvoiceItems.Add(new SaleInvoiceItem
            {
                SaleInvoiceId  = invoice.Id,
                PartId         = part.Id,
                Quantity       = item.Quantity,
                UnitPrice      = item.UnitPrice,
                BuyPriceAtSale = part.BuyPrice,
                LineTotal      = item.Quantity * item.UnitPrice,
                PartSource     = item.PartSource,
                MachineId      = item.MachineId
            });

            switch (item.PartSource)
            {
                case "Stock":
                    // Deduct from inventory
                    part.Quantity  -= item.Quantity;
                    part.UpdatedAt  = DateTime.UtcNow;
                    break;

                case "External":
                    // Part sourced externally — no stock change
                    break;

                case "Workshop":
                    // Deduct from machine balance (part already taken from stock earlier)
                    var machine = await db.Machines.FindAsync(item.MachineId!.Value);
                    if (machine is not null)
                    {
                        decimal lineValue = item.Quantity * item.UnitPrice;
                        machine.Balance  -= lineValue;

                        // Log machine transaction for traceability
                        var machineTx = new MachineTransaction
                        {
                            MachineId      = machine.Id,
                            TxType         = "PaymentCash",
                            Amount         = lineValue,
                            RunningBalance = machine.Balance,
                            Description    = $"بيع من فاتورة {invoiceNumber}: {part.Name} x{item.Quantity}",
                            CreatedAt      = DateTime.UtcNow
                        };
                        db.MachineTransactions.Add(machineTx);
                    }
                    break;
            }
        }

        // ── Update drawer (cash portion) ──────────────────────
        if (paid > 0)
        {
            drawer.Balance   += paid;
            drawer.UpdatedAt  = DateTime.UtcNow;

            db.DrawerTransactions.Add(new DrawerTransaction
            {
                TxType        = "Sale",
                Amount        = paid,
                BalanceAfter  = drawer.Balance,
                Note          = invoiceNumber,
                SaleInvoiceId = invoice.Id,
                CreatedAt     = DateTime.UtcNow
            });
        }

        // ── Update customer debt (credit) ─────────────────────
        if (dto.SaleType == "Credit" && customer is not null && remaining > 0)
            customer.TotalDebt += remaining;

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return ServiceResult<CreateSaleResultDto>.Created(new(
            invoiceNumber, total, paid, remaining,
            dto.SaleType == "Cash" ? drawer.Balance : null,
            dto.SaleType == "Credit" ? customer?.TotalDebt : null
        ));
    }
    catch
    {
        await tx.RollbackAsync();
        throw;
    }
}

    // ── INVOICE NUMBER GENERATOR ─────────────────────────────
    private async Task<string> GenerateInvoiceNumberAsync()
    {
        int year = DateTime.UtcNow.Year;
        int count = await db.SaleInvoices
            .CountAsync(i => i.CreatedAt.Year == year);
        return $"INV-{year}-{(count + 1):D5}";
    }
}


// ============================================================
// SalesController.cs
// ============================================================
