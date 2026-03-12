using Aplicacion.DTOs.Employee.Overtime;
using Aplicacion.Services;
using Aplicacion.UseCases;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class OvertimeEndpoints
    {
        public static void MapOvertimeEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes
                .MapGroup("/api/overtime")
                .WithTags("Overtime")
                .RequireAuthorization();

            group.MapPost("/", async (RequestOvertimeDTO dto, ClaimsPrincipal principal, TFGContext db, OvertimeUseCase app) =>
            {
                try
                {
                    if (!dto.HoursRequested.HasValue)
                        return Results.BadRequest(new { success = false, message = "Las horas extra son obligatorias." });

                    var employeeUuid = await ResolveEmployeeUuidAsync(principal, db);
                    if (!employeeUuid.HasValue)
                        return Results.BadRequest(new { success = false, message = UserFriendlyErrorMessages.NoEmployeeAssociated });

                    var success = await app.RequestOvertime(employeeUuid.Value, dto.WorkDate, dto.HoursRequested.Value, dto.RateType);
                    return success 
                        ? Results.Ok(new { success = true, message = "Solicitud de horas extra creada exitosamente" })
                        : Results.BadRequest(new { success = false, message = "No se pudo crear la solicitud de horas extra" });
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(new { success = false, message = ex.Message });
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(new { success = false, message = UserFriendlyErrorMessages.OperationFailed });
                }
            });

            group.MapGet("/mine", async (ClaimsPrincipal principal, TFGContext db, OvertimeUseCase app) =>
            {
                var employeeUuid = await ResolveEmployeeUuidAsync(principal, db);
                if (!employeeUuid.HasValue)
                    return Results.BadRequest("error, intentalo mas tarde");

                return Results.Ok(await app.GetMine(employeeUuid.Value));
            });

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, TFGContext db, OvertimeUseCase app) =>
            {
                var employeeUuid = await ResolveEmployeeUuidAsync(principal, db);
                if (!employeeUuid.HasValue)
                    return Results.BadRequest(new { success = false, message = UserFriendlyErrorMessages.NoEmployeeAssociated });

                var success = await app.CancelPending(uuid, employeeUuid.Value);
                return success
                    ? Results.Ok(new { success = true, message = "Solicitud de horas extra cancelada." })
                    : Results.BadRequest(new { success = false, message = "Solo puedes cancelar solicitudes pendientes." });
            });

            group.MapGet("/company/{uuid:required:guid}", async (Guid uuid, OvertimeUseCase app) =>
            {
                return Results.Ok(await app.GetByCompany(uuid));
            });

            group.MapPatch("/{uuid:guid}/approve/{hours:required:decimal}", async (Guid uuid, decimal hours, OvertimeUseCase app) =>
            {
                var success = await app.Approve(uuid, hours);
                return success ? Results.Ok() : Results.NotFound();
            });

            group.MapPatch("/{uuid:guid}/reject", async (Guid uuid, OvertimeUseCase app) =>
            {
                var success = await app.Reject(uuid);
                return success ? Results.Ok() : Results.NotFound();
            });
        }

        private static async Task<Guid?> ResolveEmployeeUuidAsync(ClaimsPrincipal principal, TFGContext db)
        {
            var employeeClaim = principal.FindFirst("EmployeeUuid")?.Value;
            if (Guid.TryParse(employeeClaim, out var employeeUuid) && employeeUuid != Guid.Empty)
                return employeeUuid;

            var accountClaim = principal.FindFirst("AccountUuid")?.Value;
            if (!Guid.TryParse(accountClaim, out var accountUuid) || accountUuid == Guid.Empty)
                return null;

            return await db.Accounts
                .Where(a => a.Uuid == accountUuid && a.DeletedAt == null)
                .Select(a => (Guid?)a.EmployeeUuid)
                .FirstOrDefaultAsync();
        }
    }
}
