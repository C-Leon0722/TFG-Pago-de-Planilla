namespace FrontendTFG.DTOs.RRHH;

public class PayrollPeriodDTO
{
    public Guid Uuid { get; set; }
    public Guid CalendarUuid { get; set; }
    public int PeriodNo { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateOnly PayDate { get; set; }
    public string? Status { get; set; }
}
