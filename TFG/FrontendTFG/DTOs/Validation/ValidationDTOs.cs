namespace FrontendTFG.DTOs.Validation;

public class ValidatePayrollExecutionRequestDTO
{
    public Guid PeriodUuid { get; set; }
}

public class ValidatePayrollExecutionResponseDTO
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

public class ValidateLeaveRequestRequestDTO
{
    public Guid EmployeeUuid { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public Guid LeaveTypeUuid { get; set; }
}

public class ValidateLeaveRequestResponseDTO
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public decimal? AvailableDays { get; set; }
}

public class ValidateAttendanceCheckInRequestDTO
{
    public Guid EmployeeUuid { get; set; }
}

public class ValidateAttendanceCheckInResponseDTO
{
    public bool CanCheckIn { get; set; }
    public List<string> Errors { get; set; } = new();
    public TimeOnly? ScheduledStartTime { get; set; }
    public TimeOnly? EarliestAllowedTime { get; set; }
}
