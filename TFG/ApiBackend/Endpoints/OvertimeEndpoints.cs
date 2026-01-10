using Aplicacion.DTOs.Employee.Overtime;
using Aplicacion.UseCases;
using Infrastructura.Extensions;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class OvertimeEndpoints
    {
        public static void MapOvertimeEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes
                .MapGroup("/api/overtime")
                .WithTags("Overtime");

            group.MapPost("/", async ( RequestOvertimeDTO dto, ClaimsPrincipal principal, OvertimeUseCase app) =>
            {
                var employeeUuid = principal.GetEmployeeUuid();

                var success = await app.RequestOvertime( employeeUuid, dto.WorkDate, dto.HoursRequested, dto.RateType);

                return success ? Results.Ok() : Results.BadRequest("Solicitud de horas extra inválida");
            });

            group.MapGet("/mine", async (ClaimsPrincipal principal, OvertimeUseCase app) =>
            {
                var employeeUuid = principal.GetEmployeeUuid();

                return Results.Ok(await app.GetMine(employeeUuid));
            });

            group.MapGet("/company/{uuid:required:guid}", async (Guid uuid,OvertimeUseCase app) =>
            {
                return Results.Ok(await app.GetByCompany(uuid));
            });

            group.MapPatch("/{uuid:guid}/approve/{hours:required:decimal}", async (Guid uuid, decimal hours, OvertimeUseCase app ) =>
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
    }
}
