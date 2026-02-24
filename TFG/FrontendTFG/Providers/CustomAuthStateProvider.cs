using Aplicacion.DTOs.Login;
using Blazored.SessionStorage;
using FrontendTFG.Utils;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace FrontendTFG.Providers
{
    public class CustomAuthStateProvider : AuthenticationStateProvider
    {
        private ClaimsPrincipal claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity());
        private readonly ISessionStorageService _sessionStorage;
        private readonly IAccessTokenService _accessTokenService;
        private bool _isInitialized = false;

        public CustomAuthStateProvider(ISessionStorageService sessionStorage, IAccessTokenService accessTokenService)
        {
            _sessionStorage = sessionStorage;
            _accessTokenService = accessTokenService;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            try
            {
                var userBasicInfo = await _sessionStorage.GetItemAsync<LoginResponse>("UserInfo");

                if (userBasicInfo == null || string.IsNullOrEmpty(userBasicInfo.UserName))
                {
                    // Usuario no autenticado
                    return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
                }

                // Verificar si el access token ha expirado
                var isExpired = await _accessTokenService.IsAccessTokenExpiredAsync();
                if (isExpired)
                {
                    // El token ha expirado, intentar renovar se hará automáticamente en JwtAuthenticationHandler
                    // Por ahora, mantener el estado de autenticación basado en la sesión
                }

                // Crear los claims basados en la información del usuario
                var claims = new[]
                {
                    new Claim(ClaimTypes.Name, userBasicInfo.UserName),
                    new Claim(ClaimTypes.Role, userBasicInfo.RoleUuid.ToString()),
                    new Claim(ClaimTypes.Email, userBasicInfo.UserEmail),

                };

                var identity = new ClaimsIdentity(claims, "CustomAuth");
                var user = new ClaimsPrincipal(identity);

                return new AuthenticationState(user);
            }
            catch (Exception ex)
            {
                // Manejar la excepción según sea necesario
                Console.WriteLine($"Error en GetAuthenticationStateAsync: {ex.Message}");

                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
            }
        }

        internal async Task<LoginResponse> GetUserInfo()
        {
            return await _sessionStorage.GetItemAsync<LoginResponse>("UserInfo");
        }

        public async Task SetCurrentUser(Guid accountUuid, string userName, string userEmail, string roleName, Guid roleUuid, string accessToken, DateTime expiration, string refreshToken)
        {
            var userInfo = new LoginResponse
            {
                AccountUuid = accountUuid,
                UserName = userName,
                UserEmail = userEmail,
                RoleName = roleName,
                RoleUuid = roleUuid,
                AccessToken = accessToken,
                AccessTokenExpiration = expiration,
                RefreshToken = refreshToken
            };

            await _sessionStorage.SetItemAsync("UserInfo", userInfo);

            // Almacenar el Access Token y su expiración
            await _accessTokenService.SetAccessTokenAsync(accessToken, expiration);

            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }

        public async Task<LoginResponse> getCurrentUser()
        {
            var user = await _sessionStorage.GetItemAsync<LoginResponse>("UserInfo");

            return user;
        }

        public async Task NotifyUserAuthentication()
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }

        // Método para limpiar el usuario actual
        public async Task ClearCurrentUser()
        {
            await _sessionStorage.RemoveItemAsync("UserInfo");
            await _accessTokenService.RemoveAccessTokenAsync();
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }


    }
}