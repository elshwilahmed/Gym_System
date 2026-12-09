using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Gym_Core.DTOs;
using Gym_Core.DTOs.ExpensesDTOs;

namespace Gym_Core.Interfaces
{
    public interface IExpenseService
    {
        Task<PagedResultDTO<ExpenseDto>> GetAsync(DateTime from, DateTime to, int page);
        Task<ExpenseDto> AddAsync(ExpenseCreateDto dto, int adminId);
        Task<ExpenseDto> UpdateAsync(int id, ExpenseCreateDto dto);
        Task DeleteAsync(int id);
        Task<ProfitDto> GetProfitAsync(DateTime from, DateTime to);
    }
}
