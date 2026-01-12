using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using System.Security.Claims;

namespace ApiBackend.Endpoints;

public static class EmployeeDeductionEndpoints
{
    public static void MapEmployeeDeductionEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/employee-deductions").WithTags(nameof(EmployeeDeduction));

        group.MapGet("/employee/{employeeUuid:guid}", async (Guid employeeUuid, EmployeeDeductionUseCase app) =>
            Results.Ok(await app.GetByEmployee(employeeUuid)));

        group.MapGet("/{uuid:guid}", async (Guid uuid, EmployeeDeductionUseCase app) =>
        {
            var result = await app.GetByUuid(uuid);
            return result is EmployeeDeduction ed
                ? Results.Ok(ed)
                : Results.NotFound();
        });

        group.MapPost("/", async (UpsertEmployeeDeductionDTO dto, EmployeeDeductionUseCase app) =>
        {
            var result = await app.Create(dto);
            return Results.Created($"/api/employee-deductions/{result.Uuid}", result);
        });

        group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertEmployeeDeductionDTO dto, EmployeeDeductionUseCase app) =>
            await app.Update(uuid, dto)
                ? Results.Ok()
                : Results.NotFound());

        group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, EmployeeDeductionUseCase app) =>
            await app.Delete(uuid, principal)
                ? Results.Ok()
                : Results.NotFound());
    }
}