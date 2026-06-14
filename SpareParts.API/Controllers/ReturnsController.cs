using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace SpareParts.API.Controllers
{
    using Microsoft.AspNetCore.Mvc;
    using SpareParts.Application.DTOs.Returns;
    using SpareParts.Application.Services.Interfaces;

    [ApiController]
    [Route("api/returns")]
    public class ReturnsController(IReturnsService svc) : ControllerBase
    {
        // POST /api/returns
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateReturnDto dto)
        {
            var r = await svc.CreateReturnAsync(dto);
            return r.HttpCode switch
            {
                201 => StatusCode(201, r.Data),
                404 => NotFound(new { message = r.Message }),
                _ => BadRequest(new { message = r.Message })
            };
        }

        // GET /api/returns/invoice/{invoiceId}
        [HttpGet("invoice/{invoiceId:int}")]
        public async Task<IActionResult> GetByInvoice(int invoiceId)
            => Ok((await svc.GetReturnsByInvoiceAsync(invoiceId)).Data);

        [HttpPost("fuel")]
        public async Task<IActionResult> FuelReturn([FromBody] CreateFuelReturnDto dto)
        {
            var r = await svc.CreateFuelReturnAsync(dto);

            return r.HttpCode switch
            {
                201 => StatusCode(201, r.Data),
                404 => NotFound(new { message = r.Message }),
                _ => BadRequest(new { message = r.Message })
            };
        }
    }


}

