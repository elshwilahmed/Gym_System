using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Gym_Core.Enums;

namespace Gym_Core.Models
{
    public class StaffProfile
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public AppUser User { get; set; } = null!;

        public decimal BaseSalary { get; set; }           
        public decimal RequiredHoursPerDay { get; set; } = 8;
        public WorkDays WorkDays { get; set; } = WorkDays.Saturday | WorkDays.Sunday | WorkDays.Monday
                                               | WorkDays.Tuesday | WorkDays.Wednesday | WorkDays.Thursday;
        public int GraceMinutes { get; set; } = 15;        // not in use
        public bool IsPayrollActive { get; set; } = true;  
        public DateTime UpdatedAt { get; set; }
    }
}
