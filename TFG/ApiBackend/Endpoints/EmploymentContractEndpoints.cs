using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class EmploymentContractEndpoints
    {
        public static void MapEmploymentContractEndpoints(
            this IEndpointRouteBuilder routes)
        {
            var group = routes
                .MapGroup("/api/employment-contracts")
                .WithTags(nameof(EmploymentContract));

            group.MapGet("/employee/{employeeUuid:guid}", async ( Guid employeeUuid, EmploymentContractUseCase app) =>
            {
                return Results.Ok(await app.GetByEmployee(employeeUuid));
            });

            group.MapGet("/employee/{employeeUuid:guid}/active", async ( Guid employeeUuid, EmploymentContractUseCase app) =>
            {
                var result = await app.GetActive(employeeUuid);
                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            });

            group.MapPost("/", async ( UpsertEmploymentContractDTO dto, ClaimsPrincipal principal, EmploymentContractUseCase app) =>
            {
                var result = await app.Create(dto, principal);
                return Results.Created(
                    $"/api/employment-contracts/{result.Uuid}",
                    result);
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertEmploymentContractDTO dto, EmploymentContractUseCase app) =>
            {
                var success = await app.Update(uuid, dto);
                return success ? Results.Ok() : Results.NotFound();
            });

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, EmploymentContractUseCase app) =>
            {
                var success = await app.Delete(uuid, principal);
                return success ? Results.Ok() : Results.NotFound();
            });
        }
    }
}
