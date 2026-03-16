namespace FrontendTFG.DTOs.LeaveRequests;

public class LeaveRequestListItemDTO
{
    public Guid Uuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public Guid LeaveTypeUuid { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TotalDays { get; set; }
    public decimal? HoursRequested { get; set; }  // Agregar para mostrar horas si aplica
    public string? Reason { get; set; }
    public string? Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public string? ApprovedByName { get; set; }
}
