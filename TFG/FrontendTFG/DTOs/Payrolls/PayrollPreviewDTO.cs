namespace FrontendTFG.DTOs.Payrolls
{
    public class PayrollPreviewDTO
    {
        public Guid PeriodUuid { get; set; }
        public int PeriodNo { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public List<PayslipPreviewDTO> Payslips { get; set; } = new();
        public decimal TotalGrossEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal TotalNetPay { get; set; }
    }

    public class PayslipPreviewDTO
    {
        public Guid EmployeeUuid { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeEmail { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public decimal GrossEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }
        public decimal SpouseCreditAmount { get; set; }
        public decimal ChildrenCreditAmount { get; set; }
        public int ValidChildrenCount { get; set; }
        public bool HasSpouseCredit { get; set; }
        public List<EarningLineDTO> Earnings { get; set; } = new();
        public List<DeductionLineDTO> Deductions { get; set; } = new();
    }

    public class EarningLineDTO
    {
        public string TypeName { get; set; } = string.Empty;
        public decimal Units { get; set; }
        public decimal Rate { get; set; }
        public decimal Amount { get; set; }
    }

    public class DeductionLineDTO
    {
        public string TypeName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }
}
