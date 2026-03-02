namespace FrontendTFG.DTOs.Security;

public class AccountSecurityDTO
{
    public Guid Uuid { get; set; }
    public string PersonName { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastLogin { get; set; }
}

public class UpdateAccountStatusDTO
{
    public string Status { get; set; } = string.Empty;
}

public class UpdateAccountPasswordDTO
{
    public string NewPassword { get; set; } = string.Empty;
}
