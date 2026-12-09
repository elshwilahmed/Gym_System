using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Gym_Core.Enums;

namespace Gym_Core.Models
{
    public class PayrollAdjustment
    {
        public int Id { get; set; }
        public int PayrollRunId { get; set; }
        public PayrollRun PayrollRun { get; set; } = null!;
        public AdjustmentType Type { get; set; }
        public decimal Amount { get; set; }             // دايماً موجبة، النوع هو اللي بيحدد
        public string Reason { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int CreatedByUserId { get; set; }
    }
}
