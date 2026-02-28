using Blazored.SessionStorage;
using FrontendTFG.DTOs.Auth;
using FrontendTFG.DTOs.User;
using FrontendTFG.Utils;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace FrontendTFG.Providers
{
    public class CustomAuthStateProvider : AuthenticationStateProvider
    {
        private readonly ISessionStorageService _sessionStorage;
        private readonly IAccessTokenService _accessTokenService;
        private bool _isInitialized;

        public CustomAuthStateProvider(ISessionStorageService sessionStorage, IAccessTokenService accessTokenService)
        {
            _sessionStorage = sessionStorage;
            _accessTokenService = accessTokenService;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            try
            {
                var userInfo = await _sessionStorage.GetItemAsync<LoginResponse>("UserInfo");
                if (userInfo is null || string.IsNullOrWhiteSpace(userInfo.UserName))
                {
                    return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
                }

                var claims = new[]
                {
                    new Claim(ClaimTypes.Name, userInfo.UserName),
                    new Claim(ClaimTypes.Role, userInfo.RoleUuid.ToString()),
                    new Claim(ClaimTypes.Email, userInfo.UserEmail),
                    new Claim("AccountUuid", userInfo.AccountUuid.ToString())
                };

                var identity = new ClaimsIdentity(claims, "CustomAuth");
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
            await _accessTokenService.SetAccessTokenAsync(accessToken, expiration);
            await _accessTokenService.SetRefreshTokenAsync(refreshToken);
            RolesHelper.Initialize(roleUuid);

            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }

        public async Task<LoginResponse?> GetCurrentUser()
        {
            return await _sessionStorage.GetItemAsync<LoginResponse>("UserInfo");
        }

        public Task NotifyUserAuthentication()
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
            return Task.CompletedTask;
        }

        public async Task ClearCurrentUser()
        {
            await _sessionStorage.RemoveItemAsync("UserInfo");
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
                var existingUser = await _sessionStorage.GetItemAsync<LoginResponse>("UserInfo");
                if (existingUser is not null && !string.IsNullOrWhiteSpace(existingUser.UserName))
                {
                    RolesHelper.Initialize(existingUser.RoleUuid);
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

                await _sessionStorage.SetItemAsync("UserInfo", loginResponse);
                RolesHelper.Initialize(roleUuid);
                NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error restoring session from token: {ex.Message}");
                return false;
            }
        }

        private static Guid MapRoleNameToUuid(string roleName)
        {
            if (string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(RoleConstants.Admin, out var admin))
                return admin;

            if (string.Equals(roleName, "RRHH", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(RoleConstants.RRHH, out var rrhh))
                return rrhh;

            if (string.Equals(roleName, "Director", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(RoleConstants.Director, out var director))
                return director;

            if (string.Equals(roleName, "Colaborador", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(RoleConstants.Colaborador, out var collaborator))
                return collaborator;

            return Guid.Empty;
        }
    }
}