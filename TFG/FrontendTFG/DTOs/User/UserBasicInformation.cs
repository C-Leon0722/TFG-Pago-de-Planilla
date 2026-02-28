namespace FrontendTFG.DTOs.User;

public class UserBasicInformation
{
    public Guid Uuid { get; set; }
    public Guid RoleUuid { get; set; }
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public required string RoleName { get; set; }
}
