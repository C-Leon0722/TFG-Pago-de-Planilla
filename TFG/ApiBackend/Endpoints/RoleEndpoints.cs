using Aplicacion.DTOs.Companies;
using Aplicacion.DTOs.User;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace ApiBackend.Endpoints;

public static class RoleEndpoints
{
    public static void MapRoleEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/Role").WithTags(nameof(Role));

        group.MapGet("/", async (RoleUseCase app) =>
        {
            return await app.GetAllRoles();
        })
        .WithName("GetAllRoles");

        group.MapGet("/{uuid}", async Task<Results<Ok<Role>, NotFound>> (Guid uuid, RoleUseCase app) =>
        {
            return await app.GetRoleByUuid(uuid) is Role model ? TypedResults.Ok(model) : TypedResults.NotFound();
        })
        .WithName("GetRoleByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpsertRoleDTO account, RoleUseCase app) =>
        {
            var success = await app.UpdateRole(uuid, account);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateRole");

        group.MapPost("/", async (UpsertRoleDTO account, RoleUseCase app) =>
        {
            var newRole = await app.CreateRole(account);

            return TypedResults.Created($"/api/Role/{newRole.Uuid}", newRole);
        })
        .WithName("CreateRole");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound, BadRequest>> (Guid uuid, ClaimsPrincipal principal, RoleUseCase app) =>
        {
            if (principal == null)
                return TypedResults.BadRequest();

            var success = await app.DeleteRole(uuid, principal);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteRole");
    }
}
