namespace Aplicacion.DTOs.Employee;

public sealed class AguinaldoRecordResponse
{
    public Guid Uuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public int Year { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public decimal BaseAmount { get; set; }
    public decimal AguinaldoAmount { get; set; }
    public DateOnly? PaidAt { get; set; }
}
