using Aplicacion.DTOs;
using Aplicacion.DTOs.DeductionType;
using Aplicacion.UseCases;
using Dominio.Entidades;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class DeductionTypeEndpoints
    {
        public static void MapDeductionTypeEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/deduction-types").WithTags(nameof(DeductionType));

            group.MapGet("/", async (DeductionTypeUseCase app) =>
                Results.Ok(await app.GetAll()));

            group.MapGet("/{uuid:guid}", async (Guid uuid, DeductionTypeUseCase app) =>
            {
                var result = await app.GetByUuid(uuid);
                return result is DeductionType d
                    ? Results.Ok(d)
                    : Results.NotFound();
            });

            group.MapPost("/", async (UpsertDeductionTypeDTO dto, DeductionTypeUseCase app) =>
            {
                var result = await app.Create(dto);
                return Results.Created($"/api/deduction-types/{result.Uuid}", result);
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertDeductionTypeDTO dto, DeductionTypeUseCase app) =>
                await app.Update(uuid, dto)
                    ? Results.Ok()
                    : Results.NotFound());

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, DeductionTypeUseCase app) =>
                await app.Delete(uuid, principal)
                    ? Results.Ok()
                    : Results.BadRequest("No se puede eliminar, ya fue usada en planilla"));
        }
    }
}
