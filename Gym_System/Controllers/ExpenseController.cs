using System.Security.Claims;
using Gym_Core.DTOs;
using Gym_Core.DTOs.ExpensesDTOs;
using Gym_Core.Interfaces;
using Gym_Core.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Gym_System.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class ExpenseController : ControllerBase
    {
        private readonly IExpenseService svc;
        public ExpenseController(IExpenseService svc) => this.svc = svc;
        private int AdminId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet("GetExpenses")]
        public async Task<ActionResult> Get([FromQuery] DateTime from, [FromQuery] DateTime to, [FromQuery] int page = 1)
            => Ok(APIResponse<PagedResultDTO<ExpenseDto>>.Success(await svc.GetAsync(from, to, page)));

        [HttpPost("AddExpense")]
        public async Task<ActionResult> Add(ExpenseCreateDto dto)
            => Ok(APIResponse<ExpenseDto>.Success(await svc.AddAsync(dto, AdminId), "Expense added"));

        [HttpPut("UpdateExpense/{id:int}")]
        public async Task<ActionResult> Update(int id, ExpenseCreateDto dto)
            => Ok(APIResponse<ExpenseDto>.Success(await svc.UpdateAsync(id, dto)));

        [HttpDelete("DeleteExpense/{id:int}")]
        public async Task<ActionResult> Delete(int id)
        {
            await svc.DeleteAsync(id);
            return Ok(APIResponse<string>.Success(null!, "Deleted"));
        }

        [HttpGet("GetProfit")]
        public async Task<ActionResult> Profit([FromQuery] DateTime from, [FromQuery] DateTime to)
            => Ok(APIResponse<ProfitDto>.Success(await svc.GetProfitAsync(from, to)));
    }
}
