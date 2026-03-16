using FrontendTFG.DTOs.Notifications;
using FrontendTFG.Providers;
using Microsoft.JSInterop;
using System.Text.Json;

namespace FrontendTFG.Services
{
    public class NotificationService
    {
        private readonly ApiService _apiService;
        private readonly CustomAuthStateProvider _authProvider;
        private readonly IJSRuntime _jsRuntime;

        private readonly List<NotificationItemDTO> _notifications = new();
        private HashSet<string> _readIds = new(StringComparer.OrdinalIgnoreCase);
        private string? _storageKey;

        public event Action? OnNotificationsChanged;

        public NotificationService(ApiService apiService, CustomAuthStateProvider authProvider, IJSRuntime jsRuntime)
        {
            _apiService = apiService;
            _authProvider = authProvider;
            _jsRuntime = jsRuntime;
        }

        public IReadOnlyList<NotificationItemDTO> Notifications => _notifications;

        public async Task LoadFromBackendAsync()
        {
            await EnsureStorageKeyAndReadIdsAsync();

            var result = await _apiService.GetApiDataAsync<List<NotificationItemDTO>>("api/notifications/feed");
            if (!result.IsSuccess || result.Data is null)
            {
                return;
            }

            _notifications.Clear();
            _notifications.AddRange(result.Data.OrderByDescending(x => x.CreatedAt));
            OnNotificationsChanged?.Invoke();
        }

        public IReadOnlyList<NotificationItemDTO> GetRecent(int count)
            => _notifications.OrderByDescending(x => x.CreatedAt).Take(count).ToList();

        public int GetUnreadCount()
            => _notifications.Count(n => !_readIds.Contains(n.Id));

        public bool IsRead(string id)
            => _readIds.Contains(id);

        public async Task MarkAsReadAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || _readIds.Contains(id))
            {
                return;
            }

            _readIds.Add(id);
            await SaveReadIdsAsync();
            OnNotificationsChanged?.Invoke();
        }

        public async Task MarkAllAsReadAsync()
        {
            foreach (var item in _notifications)
            {
                _readIds.Add(item.Id);
            }

            await SaveReadIdsAsync();
            OnNotificationsChanged?.Invoke();
        }

        public async Task DeleteAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return;

            _notifications.RemoveAll(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
            _readIds.Remove(id);
            await SaveReadIdsAsync();
            OnNotificationsChanged?.Invoke();
        }

        private async Task EnsureStorageKeyAndReadIdsAsync()
        {
            if (!string.IsNullOrWhiteSpace(_storageKey))
            {
                return;
            }

            var user = await _authProvider.GetCurrentUser();
            if (user is null)
            {
                _storageKey = "tfg.notifications.read.anonymous";
            }
            else
            {
                _storageKey = $"tfg.notifications.read.{user.AccountUuid}";
            }

            var raw = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", _storageKey);
            if (string.IsNullOrWhiteSpace(raw))
            {
                _readIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                return;
            }

            try
            {
                var values = JsonSerializer.Deserialize<List<string>>(raw) ?? new List<string>();
                _readIds = values.ToHashSet(StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                _readIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
        }

        private async Task SaveReadIdsAsync()
        {
            await EnsureStorageKeyAndReadIdsAsync();
            var payload = JsonSerializer.Serialize(_readIds.ToList());
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", _storageKey!, payload);
        }
    }
}
