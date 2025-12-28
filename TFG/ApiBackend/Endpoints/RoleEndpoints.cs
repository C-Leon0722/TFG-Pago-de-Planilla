using Microsoft.EntityFrameworkCore;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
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

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, Role role, TFGContext db) =>
        {
            var affected = await db.Roles
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Uuid, role.Uuid)
                    .SetProperty(m => m.Name, role.Name)
                    .SetProperty(m => m.Level, role.Level)
                    .SetProperty(m => m.Status, role.Status)
                    .SetProperty(m => m.CreatedAt, role.CreatedAt)
                    .SetProperty(m => m.UpdatedAt, role.UpdatedAt)
                    .SetProperty(m => m.DeletedAt, role.DeletedAt)
                    .SetProperty(m => m.DeletedBy, role.DeletedBy)
                    );
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateRole");

        group.MapPost("/", async (Role role, TFGContext db) =>
        {
            db.Roles.Add(role);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/Role/{role.Uuid}",role);
        })
        .WithName("CreateRole");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, TFGContext db) =>
        {
            var affected = await db.Roles
                .Where(model => model.Uuid == uuid)
                .ExecuteDeleteAsync();
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteRole");
    }
}
