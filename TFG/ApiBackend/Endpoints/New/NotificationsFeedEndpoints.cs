using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints.New;

public static class NotificationsFeedEndpoints
{
    public static void MapNotificationsFeedEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/notifications/feed", async (ClaimsPrincipal user, TFGContext db) =>
        {
            Guid accountUuid;
            if (!Guid.TryParse(user.FindFirst("AccountUuid")?.Value, out accountUuid))
                accountUuid = user.GetAccountUuid();

            var account = await db.Accounts.Include(x => x.EmployeeUu).FirstOrDefaultAsync(x => x.Uuid == accountUuid);
            if (account is null) return Results.Ok(new List<NotificationFeedDto>());

            var role = account.RoleUuid.ToString().ToLowerInvariant();
            var employeeUuid = account.EmployeeUuid;
            var dept = account.EmployeeUu?.DepartmentUuid;
            var items = new List<NotificationFeedDto>();

            if (role == "019b6cd4-8d9b-7909-8343-e435b624624c")
            {
                var leaves = await db.LeaveRequests.Where(x => x.EmployeeUuid == employeeUuid).OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync();
                items.AddRange(leaves.Select(x => new NotificationFeedDto($"leave:{x.Uuid}:{x.Status?.ToLowerInvariant()}", "Solicitud actualizada", $"Estado: {x.Status}", x.CreatedAt, "/mis-solicitudes")));
                var payslips = await db.Payslips.Where(x => x.EmployeeUuid == employeeUuid).OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync();
                items.AddRange(payslips.Select(x => new NotificationFeedDto($"payslip:{x.Uuid}:published", "Colilla disponible", "Tu colilla quincenal está disponible.", x.CreatedAt, "/mis-colillas")));
            }
            else if (role == "019b6ccb-2ae4-79fe-afbf-7edd58a906cd" && dept is not null)
            {
                var pending = await db.LeaveRequests.Include(x => x.EmployeeUu).Where(x => x.Status == "Pending" && x.EmployeeUu.DepartmentUuid == dept).OrderByDescending(x => x.CreatedAt).Take(10).ToListAsync();
                items.AddRange(pending.Select(x => new NotificationFeedDto($"leave:{x.Uuid}:pending", "Solicitud pendiente", "Hay solicitudes pendientes de aprobación en tu departamento.", x.CreatedAt, "/aprobaciones")));
            }

            return Results.Ok(items.OrderByDescending(x => x.CreatedAt));
        });
    }
}

public record NotificationFeedDto(string Id, string Title, string Message, DateTime CreatedAt, string Link);
