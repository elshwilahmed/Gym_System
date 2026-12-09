using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gym_Core.Models
{
    public class StaffAdvance
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public AppUser User { get; set; } = null!;

        public DateOnly Date { get; set; }            // تاريخ السلفة (يحدد الشهر اللي بتتخصم فيه)
        public decimal Amount { get; set; }
        public string? Note { get; set; }
        public int CreatedByUserId { get; set; }
    }
}
