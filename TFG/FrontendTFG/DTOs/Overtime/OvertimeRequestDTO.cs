namespace FrontendTFG.DTOs.Overtime;

public class OvertimeRequestDTO
{
    public Guid Uuid { get; set; }
    public DateOnly RequestDate { get; set; }
    public decimal HoursRequested { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
