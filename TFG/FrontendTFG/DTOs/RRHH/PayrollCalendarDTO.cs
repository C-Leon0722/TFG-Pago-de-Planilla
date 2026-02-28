namespace FrontendTFG.DTOs.RRHH;

public class PayrollCalendarDTO
{
    public Guid Uuid { get; set; }
    public Guid CompanyUuid { get; set; }
    public string? Name { get; set; }
    public string? Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
