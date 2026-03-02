using Aplicacion.DTOs.Companies;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Extensions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace ApiBackend.Endpoints;

public static class DepartmentEndpoints
{
    public static void MapDepartmentEndpoints (this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/Department").WithTags(nameof(Department));

        group.MapGet("/", async (DepartmentUseCase departmentUseCase) =>
        {
            return await departmentUseCase.GetAllCompanies();
        })
        .WithName("GetAllDepartments");

        group.MapGet("/{uuid}", async Task<Results<Ok<Department>, NotFound>> (Guid uuid, DepartmentUseCase departmentUseCase) =>
        {
            return await departmentUseCase.GetDepartmentByUuid(uuid) is Department model ? TypedResults.Ok(model) : TypedResults.NotFound();
        })
        .WithName("GetDepartmentByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpsertDepartmentDTO department, DepartmentUseCase departmentUseCase) =>
        {
            var success = await departmentUseCase.UpdateDepartment(uuid, department);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateDepartment");

        group.MapPost("/", async (UpsertDepartmentDTO department, DepartmentUseCase departmentUseCase,ClaimsPrincipal principal) =>
        {
            department.CompanyUuid = principal.GetAccountCompany();
            var newDepartment = await departmentUseCase.CreateDepartment(department);

            return TypedResults.Created($"/api/Department/{newDepartment.Uuid}", newDepartment);
        })
        .WithName("CreateDepartment");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound, BadRequest>> (Guid uuid, ClaimsPrincipal principal, DepartmentUseCase departmentUseCase) =>
        {
            if(principal == null)
                return TypedResults.BadRequest();

            var success = await departmentUseCase.DeleteDepartment(uuid, principal);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteDepartment");
    }
}
