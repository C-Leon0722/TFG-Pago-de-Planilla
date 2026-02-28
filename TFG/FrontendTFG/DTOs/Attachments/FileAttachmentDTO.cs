namespace FrontendTFG.DTOs.Attachments;

public class FileAttachmentDTO
{
    public Guid Uuid { get; set; }
    public Guid RequestUuid { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public byte[]? FileContent { get; set; }
    public DateTime UploadedAt { get; set; }
}

public class UploadFileRequest
{
    public Guid RequestUuid { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public byte[] FileContent { get; set; } = Array.Empty<byte>();
}
