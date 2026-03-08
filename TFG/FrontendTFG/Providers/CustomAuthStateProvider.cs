using Blazored.LocalStorage;
using FrontendTFG.DTOs.Auth;
using FrontendTFG.DTOs.User;
using FrontendTFG.Utils;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace FrontendTFG.Providers
{
    public class CustomAuthStateProvider : AuthenticationStateProvider
    {
        private readonly ILocalStorageService _localStorage;
        private readonly IAccessTokenService _accessTokenService;
        private bool _isInitialized;

        public CustomAuthStateProvider(ILocalStorageService localStorage, IAccessTokenService accessTokenService)
        {
            _localStorage = localStorage;
            _accessTokenService = accessTokenService;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            try
            {
                var userInfo = await _localStorage.GetItemAsync<LoginResponse>("UserInfo");
                if (userInfo is null || string.IsNullOrWhiteSpace(userInfo.UserName))
                {
                    return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
                }

                var claims = new[]
                {
                    new Claim(ClaimTypes.Name, userInfo.UserName),
                    new Claim(ClaimTypes.Role, userInfo.RoleName),
                    new Claim(ClaimTypes.Email, userInfo.UserEmail),
                    new Claim("AccountUuid", userInfo.AccountUuid.ToString()),
                    new Claim("RoleName", userInfo.RoleName)
                };

                var identity = new ClaimsIdentity(claims, "CustomAuth", ClaimTypes.Name, ClaimTypes.Role);
                return new AuthenticationState(new ClaimsPrincipal(identity));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetAuthenticationStateAsync: {ex.Message}");
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
            }
        }

        internal async Task<LoginResponse?> GetUserInfo()
        {
            return await _localStorage.GetItemAsync<LoginResponse>("UserInfo");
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

            await _localStorage.SetItemAsync("UserInfo", userInfo);
            await _accessTokenService.SetAccessTokenAsync(accessToken, expiration);
            await _accessTokenService.SetRefreshTokenAsync(refreshToken);
            RolesHelper.Initialize(roleName);

            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }

        public async Task<LoginResponse?> GetCurrentUser()
        {
            return await _localStorage.GetItemAsync<LoginResponse>("UserInfo");
        }

        public Task NotifyUserAuthentication()
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
            return Task.CompletedTask;
        }

        public async Task ClearCurrentUser()
        {
            await _localStorage.RemoveItemAsync("UserInfo");
            await _accessTokenService.RemoveAccessTokenAsync();
            await _accessTokenService.RemoveRefreshTokenAsync();
            RolesHelper.Clear();
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }

        public async Task<bool> TryRestoreSessionFromCookiesAsync(Func<Task<UserBasicInformation?>> getUserInfoFunc)
        {
            if (_isInitialized)
            {
                return true;
            }

            _isInitialized = true;

            try
            {
                var existingUser = await _localStorage.GetItemAsync<LoginResponse>("UserInfo");
                if (existingUser is not null && !string.IsNullOrWhiteSpace(existingUser.UserName))
                {
                    RolesHelper.Initialize(existingUser.RoleName);
                    return true;
                }

                var token = await _accessTokenService.GetAccessTokenAsync();
                var expiration = await _accessTokenService.GetAccessTokenExpirationAsync();
                var refreshToken = await _accessTokenService.GetRefreshTokenAsync();

                if (string.IsNullOrWhiteSpace(token) || !expiration.HasValue || string.IsNullOrWhiteSpace(refreshToken))
                {
                    return false;
                }

                var userInfo = await getUserInfoFunc();
                if (userInfo is null)
                {
                    return false;
                }

                var roleUuid = userInfo.RoleUuid != Guid.Empty
                    ? userInfo.RoleUuid
                    : MapRoleNameToUuid(userInfo.RoleName);

                if (roleUuid == Guid.Empty)
                {
                    return false;
                }

                var loginResponse = new LoginResponse
                {
                    AccountUuid = userInfo.Uuid,
                    UserName = userInfo.FullName ?? string.Empty,
                    UserEmail = userInfo.Email ?? string.Empty,
                    RoleName = userInfo.RoleName,
                    RoleUuid = roleUuid,
                    AccessToken = token,
                    AccessTokenExpiration = expiration.Value,
                    RefreshToken = refreshToken
                };

                await _localStorage.SetItemAsync("UserInfo", loginResponse);
                RolesHelper.Initialize(userInfo.RoleName);
                NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en TryRestoreSessionFromCookiesAsync: {ex.Message}");
                return false;
            }
        }

        private static Guid MapRoleNameToUuid(string roleName)
        {
            return roleName switch
            {
                "Admin" => new Guid("019B6CCB-71F7-7CD3-9FF7-8A77B68682E7"),
                "RRHH" => new Guid("019B6CD2-D134-765F-BE73-0102B05D4686"),
                "Director de Departamento" => new Guid("019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD"),
                "Colaborador" => new Guid("019B6CD4-8D9B-7909-8343-E435B624624C"),
                _ => Guid.Empty
            };
        }
    }
}