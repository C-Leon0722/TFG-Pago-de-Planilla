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

            group.MapGet("/", async (EarningTypeUseCase earningTypeUseCase) =>
            {
                return Results.Ok(await earningTypeUseCase.GetAll());
            });

            group.MapGet("/{uuid:guid}", async (Guid uuid, EarningTypeUseCase earningTypeUseCase) =>
            {
                var result = await earningTypeUseCase.GetByUuid(uuid);
                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            });

            group.MapPost("/", async (UpsertEarningTypeDTO dto, EarningTypeUseCase earningTypeUseCase) =>
            {
                var result = await earningTypeUseCase.Create(dto);
                return Results.Created($"/api/earning-types/{result.Uuid}", result);
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertEarningTypeDTO dto, EarningTypeUseCase earningTypeUseCase) =>
            {
                var success = await earningTypeUseCase.Update(uuid, dto);
                return success ? Results.Ok() : Results.NotFound();
            });

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, EarningTypeUseCase earningTypeUseCase) =>
            {
                var success = await earningTypeUseCase.Delete(uuid, principal);
                return success
                    ? Results.Ok()
                    : Results.BadRequest("No se puede eliminar, ya fue usado");
            });
        }
    }
}
