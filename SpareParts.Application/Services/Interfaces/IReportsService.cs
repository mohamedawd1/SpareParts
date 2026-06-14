using SpareParts.Application.Common;
using SpareParts.Application.DTOs.Drawer;
using SpareParts.Application.DTOs.Reports;
using SpareParts.Application.DTOs.Sales;
using SpareParts.Infrastructure.Data;
using System.Runtime.InteropServices;

namespace SpareParts.Application.Services.Interfaces;

public interface IReportsService
{
    Task<ServiceResult<SalesReportDto>> GetSalesReportAsync(DateTime from, DateTime to);
    Task<ServiceResult<List<CustomerDebtDto>>> GetCustomerDebtsAsync();
    Task<ServiceResult<List<MachineBalanceDto>>> GetMachineBalancesAsync();
    Task<ServiceResult<DrawerReportDto>> GetDrawerReportAsync(DateTime from, DateTime to);
    Task<ServiceResult<List<SupplierDebtDto>>> GetSupplierDebtsAsync();
    Task<ServiceResult<DashboardKpiDto>> GetKpisAsync();
}

