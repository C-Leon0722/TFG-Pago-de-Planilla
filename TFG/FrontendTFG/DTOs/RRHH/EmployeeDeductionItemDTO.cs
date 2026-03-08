namespace FrontendTFG.DTOs.RRHH;

public class EmployeeDeductionItemDTO
{
    public Guid Uuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public Guid DeductionTypeUuid { get; set; }
    public decimal Amount { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Frequency { get; set; } = "BIWEEKLY";
    public string Status { get; set; } = "ACTIVE";
}