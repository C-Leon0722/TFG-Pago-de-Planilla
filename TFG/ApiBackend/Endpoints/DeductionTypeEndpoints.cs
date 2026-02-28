using Aplicacion.DTOs;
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

            group.MapGet("/", async (DeductionTypeUseCase deductionTypeUseCase) =>
                Results.Ok(await deductionTypeUseCase.GetAll()));

            group.MapGet("/{uuid:guid}", async (Guid uuid, DeductionTypeUseCase deductionTypeUseCase) =>
            {
                var result = await deductionTypeUseCase.GetByUuid(uuid);
                return result is DeductionType d
                    ? Results.Ok(d)
                    : Results.NotFound();
            });

            group.MapPost("/", async (UpsertDeductionTypeDTO dto, DeductionTypeUseCase deductionTypeUseCase) =>
            {
                var result = await deductionTypeUseCase.Create(dto);
                return Results.Created($"/api/deduction-types/{result.Uuid}", result);
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertDeductionTypeDTO dto, DeductionTypeUseCase deductionTypeUseCase) =>
                await deductionTypeUseCase.Update(uuid, dto)
                    ? Results.Ok()
                    : Results.NotFound());

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, DeductionTypeUseCase deductionTypeUseCase) =>
                await deductionTypeUseCase.Delete(uuid, principal)
                    ? Results.Ok()
                    : Results.BadRequest("No se puede eliminar, ya fue usada en planilla"));
        }
    }
}
