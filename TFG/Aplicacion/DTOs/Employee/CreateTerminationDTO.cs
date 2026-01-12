using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Employee
{
    public class CreateTerminationDTO
    {
        public Guid EmployeeUuid { get; set; }
        public DateOnly TerminationDate { get; set; }
        public string? Reason { get; set; }
        public bool IsWithEmployerLiability { get; set; }
        public bool PayNotice { get; set; }
    }
}
