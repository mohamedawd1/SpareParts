using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Fuel;
using SpareParts.Domain.Entities;

public interface IFuelService
{
    Task<ServiceResult<FuelStateDto>> GetStateAsync();
    Task<ServiceResult<List<FuelSaleDto>>> GetSalesAsync(DateTime? from, DateTime? to);
    Task<ServiceResult<List<FuelInvoiceDto>>> GetInvoicesAsync(DateTime? from, DateTime? to);
    Task<ServiceResult<FuelInvoiceDto>> GetInvoiceByIdAsync(int id);  
    Task<ServiceResult<CreateFuelSaleResultDto>>   SellAsync(CreateFuelSaleDto dto);
    Task<ServiceResult<AddFuelStockResultDto>> AddStockAsync(AddFuelStockDto dto);
    Task<ServiceResult<FuelState>> UpdatePricesAsync(UpdateFuelPricesDto dto);
}