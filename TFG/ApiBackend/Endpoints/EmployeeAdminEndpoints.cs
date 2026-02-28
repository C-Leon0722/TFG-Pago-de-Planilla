using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace ApiBackend.Endpoints;

public static class EmployeeAdminEndpoints
{
    public static void MapEmployeeAdminEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/employee-admin")
            .WithTags("EmployeeAdmin");

        group.MapGet("/active-summary", async (TFGContext db) =>
        {
            var data = await db.Employees
                .AsNoTracking()
                .Include(e => e.PersonUu)
                .Where(e => e.DeletedAt == null && e.Status == "ACTIVE")
                .OrderBy(e => e.PersonUu.LastName)
                .ThenBy(e => e.PersonUu.FirstName)
                .Select(e => new
                {
                    e.Uuid,
                    FullName = e.PersonUu.FirstName + " " + e.PersonUu.LastName,
                    e.CompanyUuid,
                    e.DepartmentUuid,
                    e.Status
                })
                .ToListAsync();

            return Results.Ok(data);
        })
        .WithName("GetActiveEmployeeSummary");
    }
}
