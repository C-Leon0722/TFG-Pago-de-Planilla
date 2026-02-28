namespace FrontendTFG.DTOs.Reports;

public class AttendanceReportItemDTO
{
    public Guid EmployeeUuid { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public DateOnly WorkDate { get; set; }
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }
    public decimal? HoursWorked { get; set; }
}

public class LeaveRequestReportItemDTO
{
    public Guid RequestUuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string LeaveType { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class PayrollReportItemDTO
{
    public Guid RunUuid { get; set; }
    public int PeriodNo { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public int TotalEmployees { get; set; }
    public decimal TotalGrossEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime ExecutedAt { get; set; }
}
