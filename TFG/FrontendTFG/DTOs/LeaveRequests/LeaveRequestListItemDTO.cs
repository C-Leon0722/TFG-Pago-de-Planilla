namespace FrontendTFG.DTOs.LeaveRequests;

public class LeaveRequestListItemDTO
{
    public Guid Uuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public Guid LeaveTypeUuid { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal TotalDays { get; set; }
    public string? Reason { get; set; }
    public string? Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
}
