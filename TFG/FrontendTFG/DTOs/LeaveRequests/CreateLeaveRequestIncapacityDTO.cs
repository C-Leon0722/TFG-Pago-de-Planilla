namespace FrontendTFG.DTOs.LeaveRequests;

public class CreateLeaveRequestIncapacityDTO
{
    public Guid LeaveTypeUuid { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string? Reason { get; set; }
    public List<CreateLeaveAttachmentDTO> Attachments { get; set; } = new();
}
