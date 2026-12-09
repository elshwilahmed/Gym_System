using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gym_Core.DTOs.ExpensesDTOs
{
    public class ExpenseCreateDto
    {
        [Required] public DateTime Date { get; set; }
        [Range(0.01, 100000000)] public decimal Amount { get; set; }
        [Required, MaxLength(30)] public string Category { get; set; } = "Other";
        [Required, MaxLength(300)] public string Description { get; set; } = "";
    }

    public class ExpenseDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Category { get; set; } = "";
        public string Description { get; set; } = "";
        public bool IsSalary { get; set; }       // مصروف راتب (مش بيتعدّل/يتحذف من هنا)
    }

    public class ProfitDto
    {
        public decimal TotalPaid { get; set; }        // اشتراكات
        public decimal TotalRefunded { get; set; }
        public decimal Revenue => TotalPaid - TotalRefunded;
        public decimal SalariesTotal { get; set; }
        public decimal OtherExpensesTotal { get; set; }
        public decimal ExpensesTotal => SalariesTotal + OtherExpensesTotal;
        public decimal NetProfit => Revenue - ExpensesTotal;
        public List<CategoryTotalDto> ByCategory { get; set; } = new();
    }

    public class CategoryTotalDto { public string Category { get; set; } = ""; public decimal Total { get; set; } }
}
