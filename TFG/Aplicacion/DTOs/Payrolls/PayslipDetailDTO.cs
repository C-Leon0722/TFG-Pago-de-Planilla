namespace Aplicacion.DTOs.Payrolls
{
    public class PayslipDetailDTO
    {
        public Guid Uuid { get; set; }
        public DateTime CreatedAt { get; set; }
        public decimal GrossEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay => GrossEarnings - TotalDeductions;

        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeEmail { get; set; } = string.Empty;
        public int PeriodNo { get; set; }
        public DateOnly? PeriodStartDate { get; set; }
        public DateOnly? PeriodEndDate { get; set; }
        public DateOnly? PayDate { get; set; }

        public List<PayslipEarningItemDTO> Earnings { get; set; } = new();
        public List<PayslipDeductionItemDTO> Deductions { get; set; } = new();
    }

    public class PayslipEarningItemDTO
    {
        public string TypeName { get; set; } = string.Empty;
        public decimal Units { get; set; }
        public decimal Rate { get; set; }
        public decimal Amount { get; set; }
    }

    public class PayslipDeductionItemDTO
    {
        public string TypeName { get; set; } = string.Empty;
        public string TypeCode { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }
}
