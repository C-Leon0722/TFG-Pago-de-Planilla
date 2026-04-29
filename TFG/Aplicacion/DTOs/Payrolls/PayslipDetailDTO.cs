namespace Aplicacion.DTOs.Payrolls
{
    public class PayslipDetailDTO
    {
        public Guid Uuid { get; set; }
        public DateTime CreatedAt { get; set; }
        public decimal GrossEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay => Math.Max(GrossEarnings - TotalDeductions, 0m);

        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeEmail { get; set; } = string.Empty;
        public string EmployeeIdentification { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string JobPositionName { get; set; } = string.Empty;
        
        public int PeriodNo { get; set; }
        public DateOnly? PeriodStartDate { get; set; }
        public DateOnly? PeriodEndDate { get; set; }
        public DateOnly? PayDate { get; set; }

        public decimal ContractBaseSalary { get; set; }
        public decimal HourlyRate { get; set; }
        public decimal RegularHoursWorked { get; set; }

        public decimal SpouseCreditAmount { get; set; }
            public decimal ChildrenCreditAmount { get; set; }
            public int ValidChildrenCount { get; set; }
            public bool HasSpouseCredit { get; set; }
            public int PeriodsInMonth { get; set; } = 1;

            public List<PayslipEarningItemDTO> Earnings { get; set; } = new();
            public List<PayslipDeductionItemDTO> Deductions { get; set; } = new();
        }

    public class PayslipEarningItemDTO
    {
        public string TypeName { get; set; } = string.Empty;
        public string TypeCode { get; set; } = string.Empty;
        public decimal Units { get; set; }
        public decimal Rate { get; set; }
        public decimal Amount { get; set; }
    }

    public class PayslipDeductionItemDTO
    {
        public string TypeName { get; set; } = string.Empty;
        public string TypeCode { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal? PercentageRate { get; set; }
    }
}
