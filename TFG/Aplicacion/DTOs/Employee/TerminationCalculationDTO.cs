namespace Aplicacion.DTOs.Employee;

public class TerminationCalculationDTO
{
    public Guid EmployeeUuid { get; set; }
    public DateOnly TerminationDate { get; set; }
    public string? Reason { get; set; }
    public decimal NoticePaid { get; set; }
    public decimal UnusedVacationPaid { get; set; }
    public decimal SeverancePaid { get; set; }
    public decimal ProportionalBonusPaid { get; set; }
    public decimal RetirementFundPaid { get; set; }
    public decimal TotalSettlement { get; set; }
}
