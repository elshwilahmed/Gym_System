using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Gym_Core.Enums;

namespace Gym_Core.Models
{
    public class StaffAttendance
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public AppUser User { get; set; } = null!;

        public DateOnly WorkDate { get; set; }        // يوم الجيم (تاريخ بس)
        public DateTime CheckIn { get; set; }
        public DateTime? CheckOut { get; set; }       // null = نسي الانصراف
        public AttendanceStatus Status { get; set; }
        public bool IsManual { get; set; }            // اتعدّل يدوي من الأدمن
        public string? Note { get; set; }
        public int? EditedByUserId { get; set; }
    }
}
