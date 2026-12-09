using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Gym_Core.Enums;

namespace Gym_Core.Models
{
    public class PayrollRun
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public AppUser User { get; set; } = null!;

        public int Year { get; set; }
        public int Month { get; set; }
        public PayrollStatus Status { get; set; } = PayrollStatus.Draft;

        // ===== Snapshot (بيتجمّد عند الصرف) =====
        public decimal BaseSalary { get; set; }
        public decimal RequiredHoursPerDay { get; set; }
        public int WorkingDaysInMonth { get; set; }
        public int DaysPresent { get; set; }
        public int DaysAbsent { get; set; }
        public decimal RequiredHours { get; set; }
        public decimal ActualHours { get; set; }
        public decimal HoursDiff { get; set; }          // + إضافي / − نقص
        public decimal HourlyRate { get; set; }
        public decimal HoursAmount { get; set; }        // HoursDiff × HourlyRate
        public decimal AdvancesTotal { get; set; }

        public decimal AutoNet { get; set; }            // الصافي المحسوب تلقائي (للمقارنة)
        public decimal AdjustmentsTotal { get; set; }   // مجموع المكافآت − الخصومات اليدوية
        public decimal? NetOverride { get; set; }       // تعديل مباشر للصافي (اختياري)
        public string? OverrideReason { get; set; }
        public decimal FinalNet { get; set; }           // اللي هيتصرف فعلاً

        public DateTime? PaidAt { get; set; }
        public int? PaidByUserId { get; set; }

        public ICollection<PayrollAdjustment> Adjustments { get; set; } = new List<PayrollAdjustment>();

    }
}
