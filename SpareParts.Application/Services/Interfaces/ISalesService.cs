using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Sales;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;
using System.Runtime.InteropServices;

namespace SpareParts.Application.Services.Interfaces;

public interface ISalesService
{
    Task<ServiceResult<List<SaleInvoiceDto>>> GetAllAsync(DateTime? from, DateTime? to, string? saleType, int? customerId);
    Task<ServiceResult<SaleInvoiceDetailDto>> GetByIdAsync(int id);
    Task<ServiceResult<CreateSaleResultDto>> CreateAsync(CreateSaleDto dto);
}