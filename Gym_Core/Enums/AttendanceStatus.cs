using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gym_Core.Enums
{
    public enum AttendanceStatus
    {
        Present = 1,       // حضر وانصرف
        MissingCheckOut,   // حضر ونسي ينصرف
        Absent,            // غياب (بيتحسب تلقائي، مش مخزن)
        Leave              // إجازة معتمدة (يعدّلها الأدمن
    }
}
