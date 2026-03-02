namespace FrontendTFG.DTOs.RRHH;

public class CompanyDTO
{
    public Guid Uuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? LegalId { get; set; }
    public string? CountryCode { get; set; }
    public string? Status { get; set; }
}
