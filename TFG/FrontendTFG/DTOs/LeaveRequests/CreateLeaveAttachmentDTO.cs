namespace FrontendTFG.DTOs.LeaveRequests;

public class CreateLeaveAttachmentDTO
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string ContentBase64 { get; set; } = string.Empty;
}
