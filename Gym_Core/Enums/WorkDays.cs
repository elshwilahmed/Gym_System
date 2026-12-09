using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gym_Core.Enums
{
    [Flags]
    public enum WorkDays
    {
        None = 0,
        Saturday = 1,      // 1000000
        Sunday = 2,        // 0100000
        Monday = 4,
        Tuesday = 8,
        Wednesday = 16,
        Thursday = 32,
        Friday = 64
    }
}
