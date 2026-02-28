using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class TerminationEndpoints
    {
        public static void MapTerminationEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/terminations")
                              .WithTags(nameof(Termination))
                              .RequireAuthorization();

            group.MapPost("/", async (CreateTerminationDTO dto, TerminationUseCase app) =>
            {
                var result = await app.TerminateEmployee(dto);
                return Results.Created($"/api/terminations/{result.Uuid}", result);
            });

            group.MapGet("/company/mine", async (ClaimsPrincipal principal, TFGContext db, TerminationUseCase app) =>
            {
                var employeeUuid = principal.GetEmployeeUuid();
                var companyUuid = await db.Employees
                    .Where(e => e.Uuid == employeeUuid)
                    .Select(e => e.CompanyUuid)
                    .FirstOrDefaultAsync();

                if (companyUuid == Guid.Empty)
                    return Results.BadRequest("No se pudo determinar la compañía del usuario.");

                var data = await app.GetByCompany(companyUuid);
                return Results.Ok(data);
            });

            group.MapGet("/employee/{employeeUuid:guid}", async (Guid employeeUuid, TerminationUseCase app) =>
            {
                var result = await app.GetByEmployee(employeeUuid);
                return result is null ? Results.NotFound() : Results.Ok(result);
            });
        }
    }
}
