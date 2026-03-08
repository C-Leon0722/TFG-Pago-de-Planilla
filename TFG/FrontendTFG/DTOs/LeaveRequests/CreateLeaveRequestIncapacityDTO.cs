namespace FrontendTFG.DTOs.LeaveRequests;

public class CreateLeaveRequestIncapacityDTO
{
    public Guid LeaveTypeUuid { get; set; }
    public DateTime StartDate { get; set; }   // Cambiar de DateOnly a DateTime
    public DateTime EndDate { get; set; }     // Cambiar de DateOnly a DateTime
    public string? Reason { get; set; }
    public List<CreateLeaveAttachmentDTO> Attachments { get; set; } = new();
}
