namespace FrontendTFG.DTOs.Reports;

public class AttendanceReportItemDTO
{
    public Guid EmployeeUuid { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public DateOnly WorkDate { get; set; }
    public TimeOnly? ExpectedStartTime { get; set; }
    public TimeOnly? ExpectedEndTime { get; set; }
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }
    public decimal? HoursWorked { get; set; }
    public string Status { get; set; } = string.Empty;
    public int MinutesLate { get; set; }
}

public class LateEntryDetailDTO
{
    public Guid EmployeeUuid { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public DateOnly WorkDate { get; set; }
    public TimeOnly? ExpectedStartTime { get; set; }
    public DateTime? CheckIn { get; set; }
    public int MinutesLate { get; set; }
}

public class LateEntriesByEmployeeReportDTO
{
    public Guid EmployeeUuid { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int TotalLateEntries { get; set; }
    public List<LateEntryDetailDTO> Details { get; set; } = new();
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
    public decimal TotalNetPaid { get; set; }
    public decimal TotalEmployerContributions { get; set; }
    public decimal TotalEmployerCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime ExecutedAt { get; set; }
}

public class PayrollPayslipReportItemDTO
{
    public Guid PayslipUuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int PeriodNo { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal GrossEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPaid { get; set; }
    public decimal EmployerContributions { get; set; }
    public decimal EmployerTotalCost { get; set; }
}
