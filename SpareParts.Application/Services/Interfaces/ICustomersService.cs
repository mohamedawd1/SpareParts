using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Customers;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;
using System.Runtime.InteropServices;

namespace SpareParts.Application.Services.Interfaces;

public interface ICustomersService
{
    Task<ServiceResult<List<CustomerDto>>> GetAllAsync();
    Task<ServiceResult<CustomerDto>> GetByIdAsync(int id);
    Task<ServiceResult<CustomerDto>> CreateAsync(CreateCustomerDto dto);
    Task<ServiceResult<CustomerDto>> UpdateAsync(int id, CreateCustomerDto dto);
    Task<ServiceResult> DeleteAsync(int id);
    Task<ServiceResult<List<CustomerPaymentDto>>> GetPaymentsAsync(int customerId);
    Task<ServiceResult<CustomerPaymentResultDto>> AddPaymentAsync(int customerId, CreateCustomerPaymentDto dto);
}
