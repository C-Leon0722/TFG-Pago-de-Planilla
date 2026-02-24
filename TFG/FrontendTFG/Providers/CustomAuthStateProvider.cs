using Aplicacion.DTOs.Login;
using Blazored.SessionStorage;
using FrontendTFG.Services;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace FrontendTFG.Providers
{
    public class CustomAuthStateProvider : AuthenticationStateProvider
    {
        private readonly ISessionStorageService _sessionStorage;
        private readonly IAccessTokenService _accessTokenService;
        private readonly DemoModeService _demoModeService;

        public CustomAuthStateProvider(ISessionStorageService sessionStorage, IAccessTokenService accessTokenService, DemoModeService demoModeService)
        {
            _sessionStorage = sessionStorage;
            _accessTokenService = accessTokenService;
            _demoModeService = demoModeService;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var demo = await _demoModeService.GetStateAsync();
            if (demo.Enabled)
            {
                var claims = new List<Claim>
                {
                    new(ClaimTypes.Name, "Usuario Demo"),
                    new(ClaimTypes.Role, demo.RoleUuid ?? string.Empty),
                    new("DepartmentUuid", demo.DepartmentUuid ?? string.Empty),
                    new("AccountUuid", string.IsNullOrWhiteSpace(demo.AccountUuid) ? Guid.NewGuid().ToString() : demo.AccountUuid)
                };

                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "DemoMode")));
            }

            try
            {
                var userBasicInfo = await _sessionStorage.GetItemAsync<LoginResponse>("UserInfo");

                if (userBasicInfo == null || string.IsNullOrEmpty(userBasicInfo.UserName))
                {
                    return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
                }

                _ = await _accessTokenService.IsAccessTokenExpiredAsync();

                var claims = new[]
                {
                    new Claim(ClaimTypes.Name, userBasicInfo.UserName),
                    new Claim(ClaimTypes.Role, userBasicInfo.RoleUuid.ToString()),
                    new Claim(ClaimTypes.Email, userBasicInfo.UserEmail),
                    new Claim("AccountUuid", userBasicInfo.AccountUuid.ToString())
                };

                var identity = new ClaimsIdentity(claims, "CustomAuth");
                return new AuthenticationState(new ClaimsPrincipal(identity));
            }
            catch
            {
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
            }
        }

        public Task RefreshAsync()
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
            return Task.CompletedTask;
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
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }

        public async Task ClearCurrentUser()
        {
            await _sessionStorage.RemoveItemAsync("UserInfo");
            await _accessTokenService.RemoveAccessTokenAsync();
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }
    }
}
