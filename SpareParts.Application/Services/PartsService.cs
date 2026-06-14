
using Microsoft.EntityFrameworkCore;
using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Parts;
using SpareParts.Application.Services.Interfaces;
using SpareParts.Domain.Entities;

using SpareParts.Infrastructure.Data;

namespace SpareParts.Application.Services;

public class PartsService(AppDbContext db) : IPartsService
{
    // ── GET ALL ──────────────────────────────────────────────
    public async Task<ServiceResult<List<PartDto>>> GetAllAsync()
    {
        var parts = await db.Parts
            .OrderBy(p => p.Name)
            .Select(p => ToDto(p))
            .ToListAsync();

        return ServiceResult<List<PartDto>>.Ok(parts);
    }

    // ── GET BY ID ────────────────────────────────────────────
    public async Task<ServiceResult<PartDto>> GetByIdAsync(int id)
    {
        var part = await db.Parts.FindAsync(id);
        return part is null
            ? ServiceResult<PartDto>.NotFound("القطعة غير موجودة")
            : ServiceResult<PartDto>.Ok(ToDto(part));
    }

    // ── GET LOW STOCK ────────────────────────────────────────
    public async Task<ServiceResult<List<PartDto>>> GetLowStockAsync(int threshold = 5)
    {
        var parts = await db.Parts
            .Where(p => p.Quantity <= threshold)
            .OrderBy(p => p.Quantity)
            .Select(p => ToDto(p))
            .ToListAsync();

        return ServiceResult<List<PartDto>>.Ok(parts);
    }

    // ── CREATE ───────────────────────────────────────────────
    public async Task<ServiceResult<PartDto>> CreateAsync(CreatePartDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return ServiceResult<PartDto>.Fail("اسم القطعة مطلوب");
        if (dto.BuyPrice <= 0 || dto.SellPrice <= 0)
            return ServiceResult<PartDto>.Fail("الأسعار يجب أن تكون أكبر من صفر");
        if (dto.Quantity < 0)
            return ServiceResult<PartDto>.Fail("الكمية لا يمكن أن تكون سالبة");

        var part = new Part
        {
            Name = dto.Name.Trim(),
            BuyPrice = dto.BuyPrice,
            SellPrice = dto.SellPrice,
            Quantity = dto.Quantity,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Parts.Add(part);
        await db.SaveChangesAsync();

        return ServiceResult<PartDto>.Created(ToDto(part));
    }

    // ── UPDATE ───────────────────────────────────────────────
    public async Task<ServiceResult<PartDto>> UpdateAsync(UpdatePartDto dto)
    {
        var part = await db.Parts.FindAsync(dto.Id);
        if (part is null)
            return ServiceResult<PartDto>.NotFound("القطعة غير موجودة");

        if (string.IsNullOrWhiteSpace(dto.Name))
            return ServiceResult<PartDto>.Fail("اسم القطعة مطلوب");
        if (dto.BuyPrice <= 0 || dto.SellPrice <= 0)
            return ServiceResult<PartDto>.Fail("الأسعار يجب أن تكون أكبر من صفر");
        if (dto.Quantity < 0)
            return ServiceResult<PartDto>.Fail("الكمية لا يمكن أن تكون سالبة");

        part.Name = dto.Name.Trim();
        part.BuyPrice = dto.BuyPrice;
        part.SellPrice = dto.SellPrice;
        part.Quantity = dto.Quantity;
        part.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return ServiceResult<PartDto>.Ok(ToDto(part));
    }

    // ── DELETE ───────────────────────────────────────────────
    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var part = await db.Parts.FindAsync(id);
        if (part is null)
            return ServiceResult.NotFound("القطعة غير موجودة");

        // Block if part is used in any invoice or machine transaction
        bool hasInvoiceItems = await db.SaleInvoiceItems.AnyAsync(i => i.PartId == id);
        bool hasMachineTx = await db.MachineTransactionItems.AnyAsync(i => i.PartId == id);

        if (hasInvoiceItems || hasMachineTx)
            return ServiceResult.Conflict("لا يمكن حذف قطعة مرتبطة بفواتير أو معاملات ورشة");

        db.Parts.Remove(part);
        await db.SaveChangesAsync();
        return ServiceResult.OkEmpty();
    }

    // ── MAPPER ───────────────────────────────────────────────
    private static PartDto ToDto(Part p) => new(
        p.Id, p.Name, p.BuyPrice, p.SellPrice,
        p.Quantity, p.CreatedAt, p.UpdatedAt
    );
}

