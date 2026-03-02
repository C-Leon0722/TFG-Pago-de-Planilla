namespace Aplicacion.DTOs.Employee
{
    public class TerminationListItemDTO
    {
        public Guid Uuid { get; set; }
        public Guid EmployeeUuid { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public DateOnly TerminationDate { get; set; }
        public string? Reason { get; set; }
        public decimal NoticePaid { get; set; }
        public decimal UnusedVacationPaid { get; set; }
        public decimal SeverancePaid { get; set; }
        public decimal ProportionalBonusPaid { get; set; }
        public decimal TotalSettlement { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
