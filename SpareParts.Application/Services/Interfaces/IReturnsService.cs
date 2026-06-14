using SpareParts.Application.Common;
using SpareParts.Domain.Entities;
using SpareParts.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace SpareParts.Application.Services.Interfaces
{
    using SpareParts.Application.Common;
    using SpareParts.Application.DTOs.Returns;

    public interface IReturnsService
    {
        Task<ServiceResult<SaleReturnDto>> CreateReturnAsync(CreateReturnDto dto);

        Task<ServiceResult<FuelReturnDto>> CreateFuelReturnAsync(CreateFuelReturnDto dto);

        Task<ServiceResult<List<SaleReturnDto>>> GetReturnsByInvoiceAsync(int invoiceId);
    }
}

