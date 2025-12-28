using Microsoft.EntityFrameworkCore;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
namespace ApiBackend.Endpoints;

public static class DepartmentEndpoints
{
    public static void MapDepartmentEndpoints (this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/Department").WithTags(nameof(Department));

        group.MapGet("/", async (TFGContext db) =>
        {
            return await db.Departments.ToListAsync();
        })
        .WithName("GetAllDepartments");

        group.MapGet("/{uuid}", async Task<Results<Ok<Department>, NotFound>> (Guid uuid, TFGContext db) =>
        {
            return await db.Departments.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid)
                is Department model
                    ? TypedResults.Ok(model)
                    : TypedResults.NotFound();
        })
        .WithName("GetDepartmentByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, Department department, TFGContext db) =>
        {
            var affected = await db.Departments
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.CompanyUuid, department.CompanyUuid)
                    .SetProperty(m => m.Name, department.Name)
                    .SetProperty(m => m.Status, department.Status)
                    .SetProperty(m => m.CreatedAt, department.CreatedAt)
                    .SetProperty(m => m.UpdatedAt, department.UpdatedAt)
                    .SetProperty(m => m.DeletedAt, department.DeletedAt)
                    .SetProperty(m => m.DeletedBy, department.DeletedBy)
                    );
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateDepartment");

        group.MapPost("/", async (Department department, TFGContext db) =>
        {
            db.Departments.Add(department);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/Department/{department.Uuid}",department);
        })
        .WithName("CreateDepartment");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, TFGContext db) =>
        {
            var affected = await db.Departments
                .Where(model => model.Uuid == uuid)
                .ExecuteDeleteAsync();
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteDepartment");
    }
}
