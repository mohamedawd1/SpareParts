using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Workshops;

public interface IMachinesService
{
    Task<ServiceResult> DeleteAsync(int id);
    Task<ServiceResult<List<MachineTransactionDto>>> GetTransactionsAsync(int machineId);
    Task<ServiceResult<List<TakenPartDto>>> GetTakenPartsAsync(int machineId);
    Task<ServiceResult<MachineTransactionResultDto>> AddTransactionAsync(CreateMachineTransactionDto dto);
}
