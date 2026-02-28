namespace FrontendTFG.DTOs.RRHH;

public class CreateTerminationDTO
{
    public Guid EmployeeUuid { get; set; }
    public DateOnly TerminationDate { get; set; }
    public string? Reason { get; set; }
    public bool IsWithEmployerLiability { get; set; }
    public bool PayNotice { get; set; }
}
