using System.Net.Http.Json;

namespace FrontendTFG.Services;

public class NotificationsService
{
    private readonly HttpClient _http;

    public NotificationsService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<NotificationDto>> GetUnreadAsync()
    {
        try
        {
            // TODO: este endpoint lo creamos en backend luego
            // Por ahora, si falla, devolvemos vacío.
            var data = await _http.GetFromJsonAsync<List<NotificationDto>>("api/notifications/unread");
            return data ?? new();
        }
        catch
        {
            return new();
        }
    }

    public async Task<bool> MarkAsReadAsync(Guid notificationUuid)
    {
        try
        {
            var res = await _http.PostAsync($"api/notifications/{notificationUuid}/read", null);
            return res.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}

public class NotificationDto
{
    public Guid Uuid { get; set; }
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
    public string? Link { get; set; }
}