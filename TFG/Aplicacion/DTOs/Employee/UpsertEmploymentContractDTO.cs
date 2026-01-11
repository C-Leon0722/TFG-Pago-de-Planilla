using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Employee
{
    public class UpsertEmploymentContractDTO
    {
        public Guid EmployeeUuid { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public required string SalaryType { get; set; }
        public decimal BaseSalary { get; set; }
        public required string PayFrequency { get; set; }
        public required string Currency { get; set; }
        public Guid WorkScheduleUuid { get; set; }
    }
}
