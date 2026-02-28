namespace FrontendTFG.DTOs.RRHH;

public class AccountDTO
{
    public Guid Uuid { get; set; }
    public Guid CompanyUuid { get; set; }
    public Guid PersonUuid { get; set; }
    public Guid RoleUuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public string? Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
