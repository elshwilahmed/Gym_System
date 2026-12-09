using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gym_Core.Models
{
    public class Expense
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Category { get; set; } = "Salary";
        public string Description { get; set; } = string.Empty;
        public int? PayrollRunId { get; set; }          // ربط بالراتب
        public int CreatedByUserId { get; set; }
    }
}
