namespace FrontendTFG.DTOs.RRHH;

public class HolidayDTO
{
    public Guid Uuid { get; set; }
    public Guid CompanyUuid { get; set; }
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsMandatory { get; set; }
}
