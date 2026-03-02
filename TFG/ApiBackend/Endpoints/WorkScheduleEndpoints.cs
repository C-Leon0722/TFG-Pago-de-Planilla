using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class WorkScheduleEndpoints
    {
        public static void MapWorkScheduleEndpoints(
            this IEndpointRouteBuilder routes)
        {
            var group = routes
                .MapGroup("/api/work-schedules")
                .WithTags(nameof(WorkSchedule));

            group.MapGet("/", async (WorkScheduleUseCase app) =>
            {
                return Results.Ok(await app.GetAll());
            });

            group.MapGet("/{uuid:guid}", async (Guid uuid, WorkScheduleUseCase app) =>
            {
                var result = await app.GetByUuid(uuid);
                return result is null ? Results.NotFound() : Results.Ok(result);
            });

            group.MapPost("/", async (UpsertWorkScheduleDTO dto, WorkScheduleUseCase app) =>
            {
                try
                {
                    var result = await app.Create(dto);
                    return Results.Created($"/api/work-schedules/{result.Uuid}", result);
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(ex.Message);
                }
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertWorkScheduleDTO dto, WorkScheduleUseCase app) =>
            {
                try
                {
                    var success = await app.Update(uuid, dto);
                    return success ? Results.Ok() : Results.NotFound();
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(ex.Message);
                }
            });

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, WorkScheduleUseCase app) =>
            {
                var success = await app.Delete(uuid, principal);
                return success ? Results.Ok() : Results.BadRequest("No se puede eliminar, está en uso");
            });
        }
    }
}
