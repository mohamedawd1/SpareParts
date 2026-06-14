using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Drawer;
using SpareParts.Application.DTOs.Fuel;
using SpareParts.Application.DTOs.Suppliers;
using SpareParts.Application.DTOs.Workshops;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;
using System.Runtime.InteropServices;

public interface ISuppliersService
{
    Task<ServiceResult<List<SupplierDto>>> GetAllAsync();
    Task<ServiceResult<SupplierDto>> GetByIdAsync(int id);
    Task<ServiceResult<SupplierDto>> CreateAsync(CreateSupplierDto dto);
    Task<ServiceResult<SupplierDto>> UpdateAsync(int id, CreateSupplierDto dto);
    Task<ServiceResult> DeleteAsync(int id);
    Task<ServiceResult<List<SupplierTransactionDto>>> GetTransactionsAsync(int supplierId);
    Task<ServiceResult<SupplierTransactionResultDto>> AddTransactionAsync(CreateSupplierTransactionDto dto);
}