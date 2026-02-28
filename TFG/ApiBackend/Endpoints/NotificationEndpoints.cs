using Aplicacion.UseCases;
using Infrastructura.Extensions;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ApiBackend.Endpoints;

public static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/notifications")
            .WithTags("Notifications")
            .RequireAuthorization();

        group.MapGet("/feed", async (ClaimsPrincipal principal, [FromServices] NotificationUseCase app) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();
            var roleName = principal.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
            var feed = await app.GetFeed(employeeUuid, roleName);
            return Results.Ok(feed);
        })
        .WithName("GetNotificationFeed");
    }
}
