using Aplicacion.DTOs.Login;
using Blazored.SessionStorage;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using System.Net.Http.Json;

namespace FrontendTFG.Services
{
    public class AccessTokenService : IAccessTokenService
    {
        private readonly ISessionStorageService _sessionStorage;
        private readonly SemaphoreSlim _refreshLock = new SemaphoreSlim(1, 1);

        private const string AccessTokenKey = "AccessToken";
        private const string AccessTokenExpirationKey = "AccessTokenExpiration";

        // ⚠️ CRÍTICO: Caché en memoria para evitar race conditions de SessionStorage
        private static string? _cachedAccessToken = null;
        private static DateTime? _cachedExpiration = null;

        public AccessTokenService(ISessionStorageService sessionStorage)
        {
            _sessionStorage = sessionStorage;
        }

        public async Task SetAccessTokenAsync(string token, DateTime expiration)
        {
            _cachedAccessToken = token;
            _cachedExpiration = expiration;
            
            await _sessionStorage.SetItemAsync(AccessTokenKey, token);
            await _sessionStorage.SetItemAsync(AccessTokenExpirationKey, expiration);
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

            // 2. Fallback: leer de SessionStorage (al iniciar la app o después de refresh)
            var token = await _sessionStorage.GetItemAsync<string>(AccessTokenKey);
            if (!string.IsNullOrEmpty(token))
            {
                var expiration = await _sessionStorage.GetItemAsync<DateTime?>(AccessTokenExpirationKey);
                
                // Validar que el token de SessionStorage tampoco esté expirado
                if (expiration.HasValue && DateTime.UtcNow < expiration.Value)
                {
                    // Actualizar caché con el valor de SessionStorage
                    _cachedAccessToken = token;
                    _cachedExpiration = expiration.Value;
                    
                    return token;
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

            // 2. Fallback: leer de SessionStorage
            var expiration = await _sessionStorage.GetItemAsync<DateTime?>(AccessTokenExpirationKey);
            if (expiration.HasValue)
            {
                _cachedExpiration = expiration.Value;
            }

            return expiration;
        }

        public async Task<bool> IsAccessTokenExpiredAsync()
        {
            var expiration = await GetAccessTokenExpirationAsync();
            if (expiration == null)
            {
                return true;
            }
            return DateTime.UtcNow >= expiration.Value;
        }

        public async Task RemoveAccessTokenAsync()
        {
            // 1. Limpiar caché en memoria
            _cachedAccessToken = null;
            _cachedExpiration = null;
            
            // 2. Limpiar SessionStorage
            await _sessionStorage.RemoveItemAsync(AccessTokenKey);
            await _sessionStorage.RemoveItemAsync(AccessTokenExpirationKey);
        }


        public async Task<bool> RefreshAccessTokenAsync(HttpClient httpClient)
        {
            //await _refreshLock.WaitAsync();
            //try
            //{
            //    // Verificar nuevamente si el token ha sido renovado por otra solicitud mientras se esperaba el lock
            //    if (!await IsAccessTokenExpiredAsync())
            //    {
            //        return true;
            //    }

            //    // Crear request con cookies habilitadas (necesario para enviar refreshToken cookie)
            //    //Esta para produccion
            //    var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/refresh");

            //    //esta para pruebas
            //    //var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/refresh");
            //    request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);

            //    // Realizar la solicitud para renovar el token
            //    var response = await httpClient.SendAsync(request);

            //    if (response.IsSuccessStatusCode)
            //    {
            //        var responseContent = await response.Content.ReadFromJsonAsync<RefreshTokenResponse>();

            //        if (responseContent?.refreshResponse != null &&
            //            !string.IsNullOrEmpty(responseContent.refreshResponse.accessToken))
            //        {
            //            // Almacenar el nuevo token y su fecha de expiración
            //            await SetAccessTokenAsync(
            //                responseContent.refreshResponse.accessToken,
            //                responseContent.refreshResponse.accessTokenExpiration);

            //            return true;
            //        }
            //    }
            //}
            //catch (Exception)
            //{
            //    // Log error if needed
            //}
            //finally
            //{
            //    _refreshLock.Release();
            //}

            //// Si la renovación falla, limpiar el token y posiblemente redirigir al usuario al inicio de sesión
            //await RemoveAccessTokenAsync();
            return false;
        }

        private class RefreshTokenResponse
        {
            public RefreshResponseDTO refreshResponse { get; set; }
        }
    }
}