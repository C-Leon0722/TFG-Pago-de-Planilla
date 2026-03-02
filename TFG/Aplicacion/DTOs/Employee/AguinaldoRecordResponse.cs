namespace Aplicacion.DTOs.Employee;

public sealed class BonusRecordResponse
{
    public Guid Uuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int Year { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public decimal BaseAmount { get; set; }
    public decimal BonusAmount { get; set; }
    public DateOnly? PaidAt { get; set; }
}
