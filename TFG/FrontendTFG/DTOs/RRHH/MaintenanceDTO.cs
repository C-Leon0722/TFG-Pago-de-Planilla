namespace FrontendTFG.DTOs.RRHH;

public class CreateDeductionTypeDTO
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string Scope { get; set; } = "EMPLOYEE";
}

public class CreateEarningTypeDTO
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
}

public class CreateDepartmentDTO
{
    public Guid CompanyUuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Status { get; set; } = "ACTIVE";
}

public class CreateJobPositionDTO
{
    public Guid CompanyUuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "ACTIVE";
}

public class CreateLeaveTypeDTO
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public bool CountsAsWork { get; set; }
    public string PaidPolicy { get; set; } = "PAID";
}

public class DeductionTypeDTO
{
    public Guid Uuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Scope { get; set; }
}

public class EarningTypeDTO
{
    public Guid Uuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
}

public class DepartmentDTO
{
    public Guid Uuid { get; set; }
    public Guid CompanyUuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Status { get; set; }
}

public class JobPositionDTO
{
    public Guid Uuid { get; set; }
    public Guid CompanyUuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Status { get; set; }
}

public class RHHLeaveTypeDTO
{
    public Guid Uuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public bool CountsAsWork { get; set; }
    public string PaidPolicy { get; set; } = "PAID";
}

public class WorkScheduleDTO
{
    public Guid Uuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal WeeklyHours { get; set; }
    public TimeOnly? DayStart { get; set; }
    public TimeOnly? DayEnd { get; set; }
    public string? DaysOfWeek { get; set; }
    public string? Notes { get; set; }
}
