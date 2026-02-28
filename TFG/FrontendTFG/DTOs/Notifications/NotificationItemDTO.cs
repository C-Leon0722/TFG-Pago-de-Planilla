namespace FrontendTFG.DTOs.Notifications;

public class NotificationItemDTO
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Link { get; set; } = string.Empty;
}
