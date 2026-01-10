using Aplicacion.DTOs;
using Aplicacion.UseCases;
using Dominio.Entidades;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class EarningTypeEndpoints
    {
        public static void MapEarningTypeEndpoints(
            this IEndpointRouteBuilder routes)
        {
            var group = routes
                .MapGroup("/api/earning-types")
                .WithTags(nameof(EarningType));

            group.MapGet("/", async (EarningTypeUseCase app) =>
            {
                return Results.Ok(await app.GetAll());
            });

            group.MapGet("/{uuid:guid}", async (Guid uuid,EarningTypeUseCase app) =>
            {
                var result = await app.GetByUuid(uuid);
                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            });

            group.MapPost("/", async (UpsertEarningTypeDTO dto,EarningTypeUseCase app) =>
            {
                var result = await app.Create(dto);
                return Results.Created($"/api/earning-types/{result.Uuid}", result);
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertEarningTypeDTO dto, EarningTypeUseCase app) =>
            {
                var success = await app.Update(uuid, dto);
                return success ? Results.Ok() : Results.NotFound();
            });

            group.MapDelete("/{uuid:guid}", async ( Guid uuid, ClaimsPrincipal principal, EarningTypeUseCase app) =>
            {
                var success = await app.Delete(uuid, principal);
                return success
                    ? Results.Ok()
                    : Results.BadRequest("No se puede eliminar, ya fue usado");
            });
        }
    }
}
