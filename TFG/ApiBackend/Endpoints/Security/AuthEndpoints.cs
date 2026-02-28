using Aplicacion.DTOs.Login;
using Aplicacion.DTOs.User;
using Aplicacion.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ApiBackend.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes
            .MapGroup("/api/auth")
            .WithTags("Auth");

        #region Login-Logout-Refresh

        group.MapPost("/login", async Task<Results<Ok<LoginResponse>, BadRequest<string>>>(HttpContext http, LoginDTO login, AuthService auth) =>
        {
            try
            {
                login.IpAddress = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                login.UserAgent = http.Request.Headers["User-Agent"].ToString();

                var loginResponse = await auth.Login(login);
                return TypedResults.Ok(loginResponse);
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

        group.MapPost("/logout", async (ClaimsPrincipal principal, AuthService auth) =>
        {
            var token = principal.FindFirstValue("RefreshToken");

            if (!string.IsNullOrEmpty(token))
            {
                await auth.Logout(token);
            }

            return TypedResults.Ok();
        })
        .RequireAuthorization()
        .WithName("Auth_Logout")
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status200OK);

        group.MapPost("/refresh", async Task<Results<Ok<RefreshResponseDTO>, UnauthorizedHttpResult>> (RefreshRequestDTO request, AuthService auth) =>
        {
            try
            {
                var result = await auth.Refresh(request.RefreshToken);
                return TypedResults.Ok(result);
            }
            catch
            {
                return TypedResults.Unauthorized();
            }
        })
        .WithName("Auth_Refresh")
        .RequireRateLimiting("login-ip-5-1m")
        .Produces<RefreshResponseDTO>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized);

        #endregion

        #region Me

        group.MapGet("/me", async Task<Results<Ok<UserBasicInformation>, UnauthorizedHttpResult, ForbidHttpResult, NotFound>>
            (ClaimsPrincipal principal, AuthService auth) =>
        {
            var accountUuid = principal.FindFirstValue("AccountUuid");
            var me = await auth.GetMe(accountUuid!);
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