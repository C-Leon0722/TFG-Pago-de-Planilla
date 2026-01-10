using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Employee
{
    public class UpsertEmployeeDeductionDTO
    {
        public Guid EmployeeUuid { get; set; }
        public Guid DeductionTypeUuid { get; set; }
        public decimal Amount { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public string Frequency { get; set; }
        public string Status { get; set; }
    }
}
