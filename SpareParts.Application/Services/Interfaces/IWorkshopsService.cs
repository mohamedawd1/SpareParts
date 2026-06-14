using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Workshops;

public interface IWorkshopsService
{
    Task<ServiceResult<List<WorkshopDto>>> GetAllAsync();
    Task<ServiceResult<WorkshopDto>> CreateAsync(CreateWorkshopDto dto);
    Task<ServiceResult> DeleteAsync(int id);
    Task<ServiceResult<List<MachineDto>>> GetMachinesAsync(int workshopId);
    Task<ServiceResult<MachineDto>> AddMachineAsync(int workshopId, CreateMachineDto dto);
}