namespace FrontendTFG.DTOs.Attendance;

public class AttendanceDTO
{
    public Guid Uuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public DateOnly WorkDate { get; set; }
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }
    public decimal? HoursWorked { get; set; }
    public string? Status { get; set; }
    public TimeOnly? ExpectedStartTime { get; set; }
    public TimeOnly? ExpectedEndTime { get; set; }
    public bool IsLate { get; set; }
    public int MinutesLate { get; set; }
    public bool IsScheduledWorkDay { get; set; } = true;
    public bool IsOvertime { get; set; }
}
