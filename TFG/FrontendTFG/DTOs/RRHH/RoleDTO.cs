namespace FrontendTFG.DTOs.RRHH;

public class RoleDTO
{
    public Guid Uuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Level { get; set; }
    public string? Status { get; set; }
}
