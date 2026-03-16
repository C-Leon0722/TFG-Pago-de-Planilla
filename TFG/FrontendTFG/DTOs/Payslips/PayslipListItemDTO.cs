namespace FrontendTFG.DTOs.Payslips
{
    public class PayslipListItemDTO
    {
        public Guid Uuid { get; set; }
        public DateTime CreatedAt { get; set; }
        public decimal GrossEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay => Math.Max(GrossEarnings - TotalDeductions, 0m);
        
        public string? EmployeeName { get; set; }
        public string? EmployeeIdentification { get; set; }
        public int PeriodNo { get; set; }
        public DateOnly? PeriodStartDate { get; set; }
        public DateOnly? PeriodEndDate { get; set; }
    }
}
