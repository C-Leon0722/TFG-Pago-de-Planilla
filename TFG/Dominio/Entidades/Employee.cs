using System.Text.Json.Serialization;

namespace Dominio.Entidades;

public partial class Employee
{
    public Guid Uuid { get; set; }

    public Guid CompanyUuid { get; set; }

    public Guid PersonUuid { get; set; }

    public Guid? DepartmentUuid { get; set; }

    public Guid? JobPositionUuid { get; set; }

    public DateOnly HireDate { get; set; }

    public string? Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public string? DeletedBy { get; set; }

    [JsonIgnore]
    public virtual Account? Account { get; set; }

    [JsonIgnore]
    public virtual ICollection<AguinaldoRecord> AguinaldoRecords { get; set; } = new List<AguinaldoRecord>();

    [JsonIgnore]
    public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();

    [JsonIgnore]
    public virtual Company? CompanyUu { get; set; }

    [JsonIgnore]
    public virtual Department? DepartmentUu { get; set; }

    [JsonIgnore]
    public virtual ICollection<EmployeeDeduction> EmployeeDeductions { get; set; } = new List<EmployeeDeduction>();

    [JsonIgnore]
    public virtual ICollection<EmploymentContract> EmploymentContracts { get; set; } = new List<EmploymentContract>();

    [JsonIgnore]
    public virtual JobPosition? JobPositionUu { get; set; }

    [JsonIgnore]
    public virtual ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();

    [JsonIgnore]
    public virtual ICollection<OvertimeRequest> OvertimeRequests { get; set; } = new List<OvertimeRequest>();

    [JsonIgnore]
    public virtual ICollection<Payslip> Payslips { get; set; } = new List<Payslip>();

    [JsonIgnore]
    public virtual Person? PersonUu { get; set; }

    [JsonIgnore]
    public virtual ICollection<Termination> Terminations { get; set; } = new List<Termination>();
}