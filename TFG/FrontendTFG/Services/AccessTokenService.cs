using Blazored.LocalStorage;
using FrontendTFG.DTOs.Auth;
using System.Net.Http.Json;

namespace FrontendTFG.Services
{
    public class AccessTokenService : IAccessTokenService
    {
        private readonly ILocalStorageService _localStorage;
        private readonly SemaphoreSlim _refreshLock = new(1, 1);

        private const string AccessTokenKey = "AccessToken";
        private const string AccessTokenExpirationKey = "AccessTokenExpiration";
        private const string RefreshTokenKey = "RefreshToken";

        private static string? _cachedAccessToken;
        private static DateTime? _cachedExpiration;
        private static string? _cachedRefreshToken;

        public AccessTokenService(ILocalStorageService localStorage)
        {
            _localStorage = localStorage;
        }

        public async Task SetAccessTokenAsync(string token, DateTime expiration)
        {
            _cachedAccessToken = token;
            _cachedExpiration = expiration;

            await _localStorage.SetItemAsync(AccessTokenKey, token);
            await _localStorage.SetItemAsync(AccessTokenExpirationKey, expiration);
        }

        public async Task<string> GetAccessTokenAsync()
        {
            // 1. Intentar leer de caché en memoria PRIMERO (rápido y confiable)
            if (!string.IsNullOrEmpty(_cachedAccessToken))
            {
                // ⚠️ VALIDAR: Asegurarse de que el token en caché NO esté expirado
                if (_cachedExpiration.HasValue && DateTime.UtcNow < _cachedExpiration.Value)
                {
                    return _cachedAccessToken;
                }
                else
                {
                    _cachedAccessToken = null;
                    _cachedExpiration = null;
                }
            }

            // 2. Fallback: leer de LocalStorage (al iniciar la app o después de refresh)
            var token = await _localStorage.GetItemAsync<string>(AccessTokenKey);
            if (!string.IsNullOrEmpty(token))
            {
                var expiration = await _localStorage.GetItemAsync<DateTime?>(AccessTokenExpirationKey);
                
                // Validar que el token de LocalStorage tampoco esté expirado
                if (expiration.HasValue && DateTime.UtcNow < expiration.Value)
                {
                    // Actualizar caché con el valor de LocalStorage
                    _cachedAccessToken = token;
                    _cachedExpiration = expiration.Value;
                    
                    return token;
                }
                else
                {
                    // Token en localStorage está expirado, limpiarlo
                    await _localStorage.RemoveItemAsync(AccessTokenKey);
                    await _localStorage.RemoveItemAsync(AccessTokenExpirationKey);
                }
            }

            return string.Empty;
        }

        public async Task<DateTime?> GetAccessTokenExpirationAsync()
        {
            // 1. Intentar leer de caché en memoria PRIMERO
            if (_cachedExpiration.HasValue)
            {
                return _cachedExpiration.Value;
            }

            // 2. Fallback: leer de LocalStorage
            var expiration = await _localStorage.GetItemAsync<DateTime?>(AccessTokenExpirationKey);
            if (expiration.HasValue)
            {
                _cachedExpiration = expiration.Value;
            }

            return expiration;
        }

        public async Task<bool> IsAccessTokenExpiredAsync()
        {
            var expiration = await GetAccessTokenExpirationAsync();
            if (!expiration.HasValue)
                return true;

            // Renovar con margen de seguridad para evitar fallos por desfase de reloj.
            var refreshThreshold = expiration.Value.AddSeconds(-30);
            return DateTime.UtcNow >= refreshThreshold;
        }

        public async Task RemoveAccessTokenAsync()
        {
            _cachedAccessToken = null;
            _cachedExpiration = null;

            await _localStorage.RemoveItemAsync(AccessTokenKey);
            await _localStorage.RemoveItemAsync(AccessTokenExpirationKey);
        }

        public async Task<string> GetRefreshTokenAsync()
        {
            if (!string.IsNullOrEmpty(_cachedRefreshToken))
            {
                return _cachedRefreshToken;
            }

            var refreshToken = await _localStorage.GetItemAsync<string>(RefreshTokenKey);
            if (!string.IsNullOrEmpty(refreshToken))
            {
                _cachedRefreshToken = refreshToken;
                return refreshToken;
            }

            return string.Empty;
        }

        public async Task SetRefreshTokenAsync(string refreshToken)
        {
            _cachedRefreshToken = refreshToken;
            await _localStorage.SetItemAsync(RefreshTokenKey, refreshToken);
        }

        public async Task RemoveRefreshTokenAsync()
        {
            _cachedRefreshToken = null;
            await _localStorage.RemoveItemAsync(RefreshTokenKey);
        }

        public async Task<bool> RefreshAccessTokenAsync(HttpClient httpClient, bool forceRefresh = false)
        {
            await _refreshLock.WaitAsync();
            try
            {
                if (!forceRefresh && !await IsAccessTokenExpiredAsync())
                {
                    return true;
                }

                var refreshToken = await GetRefreshTokenAsync();
                if (string.IsNullOrWhiteSpace(refreshToken))
                {
                    await RemoveAccessTokenAsync();
                    return false;
                }

                var response = await httpClient.PostAsJsonAsync("api/auth/refresh", new RefreshRequestDTO
                {
                    RefreshToken = refreshToken
                });

                if (!response.IsSuccessStatusCode)
                {
                    await RemoveAccessTokenAsync();
                    await RemoveRefreshTokenAsync();
                    return false;
                }

                var refreshResponse = await response.Content.ReadFromJsonAsync<RefreshResponseDTO>();
                if (refreshResponse is null || string.IsNullOrWhiteSpace(refreshResponse.AccessToken))
                {
                    await RemoveAccessTokenAsync();
                    await RemoveRefreshTokenAsync();
                    return false;
                }

                await SetAccessTokenAsync(refreshResponse.AccessToken, refreshResponse.AccessTokenExpiration);
                await SetRefreshTokenAsync(refreshResponse.RefreshToken);
                return true;
            }
            catch
            {
                await RemoveAccessTokenAsync();
                await RemoveRefreshTokenAsync();
                return false;
            }
            finally
            {
                _refreshLock.Release();
            }
        }
    }
}