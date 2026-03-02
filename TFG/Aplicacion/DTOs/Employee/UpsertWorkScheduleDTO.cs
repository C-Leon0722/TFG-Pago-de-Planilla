using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Employee
{
    public class UpsertWorkScheduleDTO
    {
        public required string Name { get; set; }
        public decimal WeeklyHours { get; set; }
        public TimeOnly DayStart { get; set; }
        public TimeOnly DayEnd { get; set; }
        public string? DaysOfWeek { get; set; }
        public string? Notes { get; set; }
    }
}
