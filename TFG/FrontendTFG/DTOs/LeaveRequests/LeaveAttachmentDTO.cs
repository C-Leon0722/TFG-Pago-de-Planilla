namespace FrontendTFG.DTOs.LeaveRequests;

public class LeaveAttachmentDTO
{
    public Guid Uuid { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
