namespace FrontendTFG.DTOs.Attendance;

public class AttendanceDTO
{
    public Guid Uuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public DateOnly WorkDate { get; set; }
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }
    public decimal? HoursWorked { get; set; }
    public string? Source { get; set; }
}
