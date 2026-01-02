using Aplicacion.DTOs.Companies;
using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using Humanizer;
using Infrastructura.Contexto;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using System;
using System.Security.Claims;
using System.Security.Principal;
namespace ApiBackend.Endpoints;

public static class EmployeeEndpoints
{
    public static void MapEmployeeEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/Employee").WithTags(nameof(Employee));

        group.MapGet("/", async (EmployeeUseCase app) =>
        {
            return await app.GetAllEmployees();
        })
        .WithName("GetAllEmployees");

        group.MapGet("/{uuid}", async Task<Results<Ok<Employee>, NotFound>> (Guid uuid, EmployeeUseCase app) =>
        {
            return await app.GetEmployeeByUuid(uuid) is Employee model ? TypedResults.Ok(model) : TypedResults.NotFound();
        })
        .WithName("GetEmployeeByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpsertEmployeeDTO employee, EmployeeUseCase app) =>
        {
            var success = await app.UpdateEmployee(uuid, employee);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateEmployee");

        group.MapPost("/", async (UpsertEmployeeDTO employee, EmployeeUseCase app) =>
        {
            var newEmployee = await app.CreateEmployee(employee);

            return TypedResults.Created($"/api/Employee/{newEmployee.Uuid}", newEmployee);
        })
        .WithName("CreateEmployee");

        group.MapPatch("{uuid:guid:required}/{status:required}", async (Guid uuid ,string status, EmployeeUseCase app) =>
        {
            var normalizedStatus = status.ToUpperInvariant();

            var validStatuses = new[]
            {
                EntitiesStatus.Active,
                EntitiesStatus.Inactive,
                EntitiesStatus.Pending,
                EntitiesStatus.Suspended
            };

            if (!validStatuses.Contains(normalizedStatus))
                return Results.BadRequest("Estado inválido");

            if (normalizedStatus == EntitiesStatus.Deleted)
                return Results.BadRequest("No se puede cambiar el estado a Borrado");

            var updated = await app.UpdateEmployeeStatus(uuid,status);

            return updated ? Results.Ok() : Results.NotFound();
        }
        );


        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound, BadRequest>> (Guid uuid, ClaimsPrincipal principal, EmployeeUseCase app) =>
        {
            if (principal == null)
                return TypedResults.BadRequest();

            var success = await app.DeleteEmployee(uuid, principal);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteEmployee");
    }
}
