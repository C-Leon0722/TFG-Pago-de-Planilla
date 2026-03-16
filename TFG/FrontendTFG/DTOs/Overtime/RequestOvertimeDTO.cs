namespace FrontendTFG.DTOs.Overtime;

public class RequestOvertimeDTO
{
    public DateOnly WorkDate { get; set; }
    public decimal? HoursRequested { get; set; }
    public string RateType { get; set; } = "OVERTIME_1_5";
}
