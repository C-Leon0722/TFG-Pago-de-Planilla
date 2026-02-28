namespace FrontendTFG.DTOs.RRHH;

public class EmployeeSummaryDTO
{
    public Guid Uuid { get; set; }
    public string FullName { get; set; } = string.Empty;
    public Guid CompanyUuid { get; set; }
    public Guid? DepartmentUuid { get; set; }
    public string? Status { get; set; }
}
