using Aplicacion.DTOs.Login;
using Aplicacion.DTOs.User;
using Aplicacion.Services;
using Infrastructura.Contexto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using TransportistAPI.Infrastructure.Security;


namespace ApiBackend.Endpoints.Security;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes
            .MapGroup("/api/auth")
            .WithTags("Auth");

        #region Login-Logout-Refresh

        // POST /api/auth/login
        group.MapPost("/login", async Task<Results<Ok<LoginResponse>, BadRequest<string>>> (HttpContext http, LoginDTO login,  AuthService auth,IConfiguration config) =>
        {
            try 
            {
                login.IpAddress = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                login.UserAgent = http.Request.Headers["User-Agent"].ToString();

                var loginResponse = auth.Login(login);

                return TypedResults.Ok(loginResponse.Result);
            }
            catch (Exception ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }
           
        })
        .WithName("Auth_Login")
        .RequireRateLimiting("login-ip-5-1m")
        .Produces<LoginResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest);

        // POST /api/auth/logout
        group.MapPost("/logout", async (HttpContext http, ClaimsPrincipal principal, AuthService auth) =>
        {
            var token = principal.FindFirstValue("RefreshToken");

            if (!string.IsNullOrEmpty(token))
                await auth.Logout(token);  

            return TypedResults.Ok();
        })
        .RequireAuthorization()
        .WithName("Auth_Logout")
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status200OK);

        // POST /api/auth/refresh-AccessToken
        group.MapPost("/refresh", async Task <Results<Ok<RefreshResponseDTO>, UnauthorizedHttpResult>> (HttpContext http, RefreshResponseDTO dto, AuthService auth, IConfiguration config) =>
        {
            try
            {
                var result = await auth.Refresh(dto.RefreshToken);
                return TypedResults.Ok(result);
            }
            catch
            {
                return TypedResults.Unauthorized();
            }
        })
        .WithName("Auth_Refresh")
        .RequireRateLimiting("login-ip-5-1m");

        #endregion

        #region Me
        group.MapGet("/me", async Task<Results<Ok<UserBasicInformation>, UnauthorizedHttpResult, ForbidHttpResult, NotFound>> (ClaimsPrincipal principal, AuthService auth) =>
        {
            var AccountUuid = principal.FindFirstValue("AccountUuid");

            var me = await auth.GetMe(AccountUuid!);

            return TypedResults.Ok(me);
        })
       .WithName("Auth_GetMe")
       .RequireAuthorization()
       .WithDescription("Devuelve el perfil del usuario autenticado (UserBasicInformation)")
       .Produces<UserBasicInformation>(StatusCodes.Status200OK)
       .Produces(StatusCodes.Status401Unauthorized)
       .Produces(StatusCodes.Status403Forbidden)
       .Produces(StatusCodes.Status404NotFound);

        #endregion
    }
}