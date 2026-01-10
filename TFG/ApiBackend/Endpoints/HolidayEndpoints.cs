using Aplicacion.DTOs.Holidays;
using Aplicacion.UseCases;
using Dominio.Entidades;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class HolidayEndpoints
    {
        public static void MapHolidayEndpoints(
            this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/holidays")
                .WithTags(nameof(Holiday));

            group.MapGet("/company/{companyUuid:guid}", async (Guid companyUuid, HolidayUseCase app) =>
            {
                return Results.Ok(await app.GetByCompany(companyUuid));
            });

            group.MapGet("/{uuid:guid}", async ( Guid uuid, HolidayUseCase app) =>
            {
                var result = await app.GetByUuid(uuid);
                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            });

            group.MapPost("/", async ( UpsertHolidayDTO dto, HolidayUseCase app) =>
            {
                var result = await app.Create(dto);
                return Results.Created( $"/api/holidays/{result.Uuid}",result);
            });

            group.MapPut("/{uuid:guid}", async ( Guid uuid, UpsertHolidayDTO dto, HolidayUseCase app) =>
            {
                var success = await app.Update(uuid, dto);
                return success ? Results.Ok() : Results.NotFound();
            });

            group.MapDelete("/{uuid:guid}", async ( Guid uuid,  ClaimsPrincipal principal, HolidayUseCase app) =>
            {
                var success = await app.Delete(uuid, principal);
                return success ? Results.Ok() : Results.NotFound();
            });
        }
    }
}
