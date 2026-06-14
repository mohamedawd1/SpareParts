using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Drawer;

public interface IDrawerService
{
    Task<ServiceResult<DrawerBalanceDto>> GetBalanceAsync();
    Task<ServiceResult<List<DrawerTransactionDto>>> GetTransactionsAsync(string? type);
    Task<ServiceResult<CreateDrawerTransactionResultDto>> AddManualTransactionAsync(CreateDrawerTransactionDto dto);
}