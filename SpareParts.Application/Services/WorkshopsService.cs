using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Workshops;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;

public class WorkshopsService(AppDbContext db) : IWorkshopsService
{
    public async Task<ServiceResult<List<WorkshopDto>>> GetAllAsync()
    {
        var list = await db.Workshops.OrderBy(w => w.Name)
            .Select(w => new WorkshopDto(w.Id, w.Name, w.CreatedAt)).ToListAsync();
        return ServiceResult<List<WorkshopDto>>.Ok(list);
    }

    public async Task<ServiceResult<WorkshopDto>> CreateAsync(CreateWorkshopDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return ServiceResult<WorkshopDto>.Fail("اسم الورشة مطلوب");
        var w = new Workshop { Name = dto.Name.Trim(), CreatedAt = DateTime.UtcNow };
        db.Workshops.Add(w);
        await db.SaveChangesAsync();
        return ServiceResult<WorkshopDto>.Created(new(w.Id, w.Name, w.CreatedAt));
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var w = await db.Workshops.FindAsync(id);
        if (w is null) return ServiceResult.NotFound("الورشة غير موجودة");
        bool hasMachineBalance = await db.Machines.AnyAsync(m => m.WorkshopId == id && m.Balance != 0);
        if (hasMachineBalance) return ServiceResult.Conflict("لا يمكن حذف ورشة بها مكائن لديها رصيد");
        db.Workshops.Remove(w);
        await db.SaveChangesAsync();
        return ServiceResult.OkEmpty();
    }

    public async Task<ServiceResult<List<MachineDto>>> GetMachinesAsync(int workshopId)
    {
        var list = await db.Machines
            .Where(m => m.WorkshopId == workshopId)
            .Select(m => new MachineDto(
                m.Id, m.WorkshopId, m.Name, m.Balance,
                db.MachineTransactions.Count(t => t.MachineId == m.Id),
                m.CreatedAt))
            .ToListAsync();
        return ServiceResult<List<MachineDto>>.Ok(list);
    }

    public async Task<ServiceResult<MachineDto>> AddMachineAsync(int workshopId, CreateMachineDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return ServiceResult<MachineDto>.Fail("اسم المكنة مطلوب");
        var w = await db.Workshops.FindAsync(workshopId);
        if (w is null) return ServiceResult<MachineDto>.NotFound("الورشة غير موجودة");

        var m = new Machine { WorkshopId = workshopId, Name = dto.Name.Trim(), Balance = 0, CreatedAt = DateTime.UtcNow };
        db.Machines.Add(m);
        await db.SaveChangesAsync();
        return ServiceResult<MachineDto>.Created(new(m.Id, m.WorkshopId, m.Name, m.Balance, 0, m.CreatedAt));
    }
}
