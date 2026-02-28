namespace FrontendTFG.DTOs.RRHH;

public class PayrollRunDTO
{
    public Guid Uuid { get; set; }
    public Guid PeriodUuid { get; set; }
    public int RunNo { get; set; }
    public DateTime? ExecutedAt { get; set; }
    public string? Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
