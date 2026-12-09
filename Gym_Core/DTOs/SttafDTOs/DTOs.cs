using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Gym_Core.Enums;

namespace Gym_Core.DTOs.SttafDTOs
{
    public class StaffProfileDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = "";
        public bool IsActive { get; set; }
        public decimal BaseSalary { get; set; }
        public decimal RequiredHoursPerDay { get; set; }
        public List<string> WorkDays { get; set; } = new();   // ["Saturday", ...]
        public bool IsPayrollActive { get; set; }
    }

    public class UpdateStaffProfileDto
    {
        [Range(0, 1000000)] public decimal? BaseSalary { get; set; }
        [Range(1, 24)] public decimal? RequiredHoursPerDay { get; set; }
        [Required, MinLength(1)] public List<string>? WorkDays { get; set; } = new();
        public bool? IsPayrollActive { get; set; } = true;
    }

    public class ManualAttendanceDto
    {
        [Required] public DateTime WorkDate { get; set; }
        [Required] public DateTime? CheckIn { get; set; }
        public DateTime? CheckOut { get; set; }
        [MaxLength(300)] public string? Note { get; set; }
    }

    public class StaffAttendanceDto
    {
        public int Id { get; set; }
        public DateOnly WorkDate { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime? CheckOut { get; set; }
        public decimal? Hours { get; set; }
        public decimal RequiredHours { get; set; }
        public decimal? Diff { get; set; }
        public string Status { get; set; } = "";
        public bool IsManual { get; set; }
        public string? Note { get; set; }
    }

    public class AdvanceCreateDto
    {
        [Required] public DateTime Date { get; set; }
        [Range(0.01, 1000000)] public decimal Amount { get; set; }
        [MaxLength(300)] public string? Note { get; set; }
    }

    public class AdvanceDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string? Note { get; set; }
    }

    public class AdjustmentCreateDto
    {
        [Required]
        public AdjustmentType Type { get; set; }
        [Range(0.01, 1000000)]
        public decimal Amount { get; set; }
        [Required, MaxLength(300)] 
        public string Reason { get; set; } = "";
    }

    public class NetOverrideDto
    {
        [Range(-1000000, 1000000)] public decimal? NetOverride { get; set; }   // null = إلغاء التعديل
        [MaxLength(300)] public string? Reason { get; set; }
    }

    public class PayrollSummaryDto          // سطر في قايمة الرواتب
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = "";
        public int Year { get; set; }
        public int Month { get; set; }
        public string Status { get; set; } = "";
        public decimal BaseSalary { get; set; }
        public decimal HoursDiff { get; set; }
        public decimal AdvancesTotal { get; set; }
        public decimal AutoNet { get; set; }
        public decimal FinalNet { get; set; }
        public bool HasManualChange { get; set; }
        public int MissingCheckOutDays { get; set; }
    }

    public class PayrollDetailDto : PayrollSummaryDto   // التقرير المفصل
    {
        public int WorkingDaysInMonth { get; set; }
        public int DaysPresent { get; set; }
        public int DaysAbsent { get; set; }
        public decimal RequiredHours { get; set; }
        public decimal ActualHours { get; set; }
        public decimal HourlyRate { get; set; }
        public decimal HoursAmount { get; set; }
        public decimal AdjustmentsTotal { get; set; }
        public decimal? NetOverride { get; set; }
        public string? OverrideReason { get; set; }
        public DateTime? PaidAt { get; set; }
        public List<StaffAttendanceDto> Days { get; set; } = new();
        public List<AdvanceDto> Advances { get; set; } = new();
        public List<AdjustmentDto> Adjustments { get; set; } = new();
        public bool IsSnapshot { get; set; }   // true = أرقام مجمّدة (Paid)
    }

    public class AdjustmentDto
    {
        public int Id { get; set; }
        public string Type { get; set; } = "";
        public decimal Amount { get; set; }
        public string Reason { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }
}
