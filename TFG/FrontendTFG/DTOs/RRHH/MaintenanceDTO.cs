namespace FrontendTFG.DTOs.RRHH;

public class CreateDeductionTypeDTO
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
}

public class CreateEarningTypeDTO
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
}

public class CreateDepartmentDTO
{
    public Guid CompanyUuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Status { get; set; } = "ACTIVE";
}

public class CreateJobPositionDTO
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class CreateLeaveTypeDTO
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public int MaxDaysPerYear { get; set; }
    public bool IsPaid { get; set; }
}

public class DeductionTypeDTO
{
    public Guid Uuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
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
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class RHHLeaveTypeDTO
{
    public Guid Uuid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public int MaxDaysPerYear { get; set; }
    public bool IsPaid { get; set; }
}
