using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Employee.LeaveRequested
{
    public class CreateLeaveRequestDTO
    {
        public Guid LeaveTypeUuid { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal? HoursRequested { get; set; }
        public string? Reason { get; set; }
    }
}
