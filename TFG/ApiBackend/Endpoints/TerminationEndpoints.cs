using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.AspNetCore.Authorization;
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
                              .RequireAuthorization(new AuthorizeAttribute { Roles = "RRHH,Admin" });

            group.MapPost("/calculate", async (CreateTerminationDTO dto, TerminationUseCase app) =>
            {
                try
                {
                    var result = await app.CalculateTermination(dto);
                    return Results.Ok(result);
                }
                catch (InvalidOperationException ex)
                {
                    return Results.BadRequest(ex.Message);
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(ex.Message);
                }
                catch
                {
                    return Results.BadRequest("error, intentalo mas tarde");
                }
            });

            group.MapPost("/", async (CreateTerminationDTO dto, TerminationUseCase app) =>
            {
                try
                {
                    var result = await app.TerminateEmployee(dto);
                    var proportionalBonus = await app.CalculateProportionalBonus(result.EmployeeUuid, result.TerminationDate);

                    return Results.Created($"/api/terminations/{result.Uuid}", new
                    {
                        result.Uuid,
                        result.EmployeeUuid,
                        result.TerminationDate,
                        result.Reason,
                        result.NoticePaid,
                        result.UnusedVacationPaid,
                        result.SeverancePaid,
                        ProportionalBonusPaid = proportionalBonus,
                        TotalSettlement = result.NoticePaid + result.UnusedVacationPaid + result.SeverancePaid + proportionalBonus,
                        result.CreatedAt
                    });
                }
                catch (InvalidOperationException ex)
                {
                    return Results.BadRequest(ex.Message);
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(ex.Message);
                }
                catch
                {
                    return Results.BadRequest("error, intentalo mas tarde");
                }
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
