using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Employee.LeaveRequested
{
    public class CreateLeaveRequestIncapacityDTO
    {
        public Guid LeaveTypeUuid { get; set; } // INC
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public string? Reason { get; set; }
        public List<CreateLeaveAttachmentDTO> Attachments { get; set; } = [];
    }
}
