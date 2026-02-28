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

        group.MapGet("/employee/{employeeUuid:guid}", async (Guid employeeUuid, EmployeeDeductionUseCase employeeDeductionUseCase) =>
            Results.Ok(await employeeDeductionUseCase.GetByEmployee(employeeUuid)));

        group.MapGet("/{uuid:guid}", async (Guid uuid, EmployeeDeductionUseCase employeeDeductionUseCase) =>
        {
            var result = await employeeDeductionUseCase.GetByUuid(uuid);
            return result is EmployeeDeduction ed
                ? Results.Ok(ed)
                : Results.NotFound();
        });

        group.MapPost("/", async (UpsertEmployeeDeductionDTO dto, EmployeeDeductionUseCase employeeDeductionUseCase) =>
        {
            var result = await employeeDeductionUseCase.Create(dto);
            return Results.Created($"/api/employee-deductions/{result.Uuid}", result);
        });

        group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertEmployeeDeductionDTO dto, EmployeeDeductionUseCase employeeDeductionUseCase) =>
            await employeeDeductionUseCase.Update(uuid, dto)
                ? Results.Ok()
                : Results.NotFound());

        group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, EmployeeDeductionUseCase employeeDeductionUseCase) =>
            await employeeDeductionUseCase.Delete(uuid, principal)
                ? Results.Ok()
                : Results.NotFound());
    }
}