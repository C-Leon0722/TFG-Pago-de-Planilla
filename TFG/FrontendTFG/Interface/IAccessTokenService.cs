public interface IAccessTokenService
{
    Task<string> GetAccessTokenAsync();
    Task<DateTime?> GetAccessTokenExpirationAsync();
    Task SetAccessTokenAsync(string token, DateTime expiration);
    Task RemoveAccessTokenAsync();
    Task<bool> IsAccessTokenExpiredAsync();
    Task<bool> RefreshAccessTokenAsync(HttpClient httpClient, bool forceRefresh = false);

    Task<string> GetRefreshTokenAsync();
    Task SetRefreshTokenAsync(string refreshToken);
    Task RemoveRefreshTokenAsync();
}