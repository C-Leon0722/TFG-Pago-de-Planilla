using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Employee.LeaveRequested
{
    public class CreateLeaveRequestDTO
    {
        public  Guid LeaveTypeUuid { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public string? Reason { get; set; }
    }
}
