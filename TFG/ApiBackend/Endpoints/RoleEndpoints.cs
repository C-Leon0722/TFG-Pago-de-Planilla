using Aplicacion.DTOs.User;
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
    public static void MapRoleEndpoints (this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/role").WithTags(nameof(Role));

        group.MapGet("/", async (TFGContext db) =>
        {
            return await db.Roles.ToListAsync();
        })
        .WithName("GetAllRoles");

        group.MapGet("/{uuid}", async Task<Results<Ok<Role>, NotFound>> (Guid uuid, TFGContext db) =>
        {
            return await db.Roles.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid)
                is Role model
                    ? TypedResults.Ok(model)
                    : TypedResults.NotFound();
        })
        .WithName("GetRoleByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpsertRoleDTO role, TFGContext db) =>
        {
            var affected = await db.Roles
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Name, role.Name)
                    .SetProperty(m => m.Level, role.Level)
                    .SetProperty(m => m.Status, role.Status)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateRole");

        group.MapPost("/", async (UpsertRoleDTO role, TFGContext db) =>
        {
            var newRole = new Role
            {
                Uuid = Guid.CreateVersion7(),
                Name = role.Name,
                Level = role.Level,
                Status = role.Status,
                CreatedAt = DateTime.UtcNow
            };

            db.Roles.Add(newRole);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/role/{newRole.Uuid}", newRole);
        })
        .WithName("CreateRole");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, ClaimsPrincipal principal, TFGContext db) =>
        {
            var affected = await db.Roles
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setter =>  setter
                    .SetProperty(m => m.DeletedAt, DateTime.UtcNow)
                    .SetProperty(m => m.DeletedBy, principal.GetPersonId())
                    .SetProperty(m => m.Status, EntitiesStatus.Deleted));
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteRole");
    }
}
