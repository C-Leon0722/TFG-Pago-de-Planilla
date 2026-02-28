namespace FrontendTFG.DTOs.LeaveRequests;

public class LeaveTypeDTO
{
    public Guid Uuid { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
