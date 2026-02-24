using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Net.Http.Json;
using System.Security.Claims;

namespace FrontendTFG.Services;

public class NotificationsService
{
    private readonly HttpClient _http;
    private readonly IJSRuntime _js;
    private readonly AuthenticationStateProvider _auth;

    public NotificationsService(HttpClient http, IJSRuntime js, AuthenticationStateProvider auth)
    {
        _http = http;
        _js = js;
        _auth = auth;
    }

    public async Task<List<NotificationDto>> GetFeedAsync()
        => await _http.GetFromJsonAsync<List<NotificationDto>>("api/notifications/feed") ?? new();

    public async Task<List<NotificationDto>> GetUnreadAsync()
    {
        var feed = await GetFeedAsync();
        var read = await GetReadIdsAsync();
        return feed.Where(x => !read.Contains(x.Id)).OrderByDescending(x => x.CreatedAt).ToList();
    }

    public async Task MarkAllAsReadAsync()
    {
        var ids = (await GetFeedAsync()).Select(x => x.Id).Distinct().ToArray();
        await _js.InvokeVoidAsync("localStorage.setItem", await ReadKeyAsync(), string.Join(",", ids));
    }

    private async Task<HashSet<string>> GetReadIdsAsync()
    {
        var raw = await _js.InvokeAsync<string>("localStorage.getItem", await ReadKeyAsync());
        return string.IsNullOrWhiteSpace(raw)
            ? new HashSet<string>()
            : raw.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
    }

    private async Task<string> ReadKeyAsync()
    {
        var state = await _auth.GetAuthenticationStateAsync();
        var accountUuid = state.User.FindFirst("AccountUuid")?.Value ?? state.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anon";
        return $"tfg.notifications.read.{accountUuid}";
    }
}

public class NotificationDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string? Link { get; set; }
}
