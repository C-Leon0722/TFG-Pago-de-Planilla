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
        public string SalaryType { get; set; }
        public decimal BaseSalary { get; set; }
        public string PayFrequency { get; set; }
        public string Currency { get; set; }
        public Guid WorkScheduleUuid { get; set; }
    }
}
