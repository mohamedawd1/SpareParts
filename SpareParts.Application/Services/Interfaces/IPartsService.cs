using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Parts;
using SpareParts.Domain.Entities;
using System.Runtime.InteropServices;

namespace SpareParts.Application.Services.Interfaces;

public interface IPartsService
{
    Task<ServiceResult<List<PartDto>>> GetAllAsync();
    Task<ServiceResult<PartDto>> GetByIdAsync(int id);
    Task<ServiceResult<List<PartDto>>> GetLowStockAsync(int threshold = 5);
    Task<ServiceResult<PartDto>> CreateAsync(CreatePartDto dto);
    Task<ServiceResult<PartDto>> UpdateAsync(UpdatePartDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}