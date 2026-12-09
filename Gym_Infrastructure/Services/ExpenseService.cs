using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Gym_Core.DTOs;
using Gym_Core.DTOs.ExpensesDTOs;
using Gym_Core.Exceptions;
using Gym_Core.Interfaces;
using Gym_Core.Models;
using Gym_Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Gym_Infrastructure.Services
{
    public class ExpenseService : IExpenseService
    {
        private readonly GymDbContext db;
        private const int PageSize = 20;
        public ExpenseService(GymDbContext db) => this.db = db;

        private static DateTime ToUtc(DateTime value)
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
            };
        }

        private static DateTime DayStartUtc(DateTime value)
        {
            var utc = ToUtc(value);
            return new DateTime(utc.Year, utc.Month, utc.Day, 0, 0, 0, DateTimeKind.Utc);
        }

        private static DateTime DayEndUtc(DateTime value)
        {
            return DayStartUtc(value).AddDays(1);
        }

        private static ExpenseDto Map(Expense e) => new()
        {
            Id = e.Id,
            Date = e.Date,
            Amount = e.Amount,
            Category = e.Category,
            Description = e.Description,
            IsSalary = e.PayrollRunId != null
        };

        public async Task<PagedResultDTO<ExpenseDto>> GetAsync(DateTime from, DateTime to, int page)
        {
            page = Math.Max(page, 1);
            var start = DayStartUtc(from);
            var end = DayEndUtc(to);

            var q = db.Expenses.Where(e => e.Date >= start && e.Date < end);
            var total = await q.CountAsync();
            var items = await q.OrderByDescending(e => e.Date).ThenByDescending(e => e.Id)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            return new PagedResultDTO<ExpenseDto>
            { Items = items.Select(Map).ToList(), Page = page, PageSize = PageSize, TotalCount = total };
        }

        public async Task<ExpenseDto> AddAsync(ExpenseCreateDto dto, int adminId)
        {
            if (dto.Category.Equals("Salary", StringComparison.OrdinalIgnoreCase))
                throw new BadRequestException("Salary expenses are created automatically from payroll.");

            var e = new Expense
            {
                Date = ToUtc(dto.Date),
                Amount = dto.Amount,
                Category = dto.Category.Trim(),
                Description = dto.Description.Trim(),
                CreatedByUserId = adminId
            };
            db.Expenses.Add(e);
            await db.SaveChangesAsync();
            return Map(e);
        }

        public async Task<ExpenseDto> UpdateAsync(int id, ExpenseCreateDto dto)
        {
            var e = await db.Expenses.FindAsync(id) ?? throw new NotFoundException("Expense not found.");
            if (e.PayrollRunId != null) throw new BadRequestException("Salary expenses can't be edited here.");
            e.Date = ToUtc(dto.Date); e.Amount = dto.Amount; e.Category = dto.Category.Trim(); e.Description = dto.Description.Trim();
            await db.SaveChangesAsync();
            return Map(e);
        }

        public async Task DeleteAsync(int id)
        {
            var e = await db.Expenses.FindAsync(id) ?? throw new NotFoundException("Expense not found.");
            if (e.PayrollRunId != null) throw new BadRequestException("Salary expenses can't be deleted here.");
            db.Expenses.Remove(e);
            await db.SaveChangesAsync();
        }

        public async Task<ProfitDto> GetProfitAsync(DateTime from, DateTime to)
        {
            var start = DayStartUtc(from);
            var end = DayEndUtc(to);

            var subsCreated = await db.Subscriptions.Where(s => s.CreatedAt >= start && s.CreatedAt < end).ToListAsync();
            var subsCancelled = await db.Subscriptions
                .Where(s => s.CancelledAt != null && s.CancelledAt >= start && s.CancelledAt < end).ToListAsync();
            var expenses = await db.Expenses.Where(e => e.Date >= start && e.Date < end).ToListAsync();

            var salaries = expenses.Where(e => e.PayrollRunId != null).Sum(e => e.Amount);
            var other = expenses.Where(e => e.PayrollRunId == null).ToList();

            return new ProfitDto
            {
                TotalPaid = subsCreated.Sum(s => s.PaidAmount ?? 0),
                TotalRefunded = subsCancelled.Sum(s => s.RefundAmount),
                SalariesTotal = salaries,
                OtherExpensesTotal = other.Sum(e => e.Amount),
                ByCategory = expenses.GroupBy(e => e.PayrollRunId != null ? "Salary" : e.Category)
                    .Select(g => new CategoryTotalDto { Category = g.Key, Total = g.Sum(x => x.Amount) })
                    .OrderByDescending(x => x.Total).ToList()
            };
        }
    }
}