using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class EmploymentContractEndpoints
    {
        public static void MapEmploymentContractEndpoints(
            this IEndpointRouteBuilder routes)
        {
            var group = routes
                .MapGroup("/api/employment-contracts")
                .WithTags(nameof(EmploymentContract));

            group.MapGet("/employee/{employeeUuid:guid}", async ( Guid employeeUuid, EmploymentContractUseCase app) =>
            {
                return Results.Ok(await app.GetByEmployee(employeeUuid));
            });

            group.MapGet("/employee/{employeeUuid:guid}/active", async ( Guid employeeUuid, EmploymentContractUseCase app) =>
            {
                var result = await app.GetActive(employeeUuid);
                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            });

            group.MapGet("/mine/active", async (ClaimsPrincipal principal, TFGContext db) =>
            {
                var employeeUuid = principal.GetEmployeeUuid();

                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                var contract = await db.EmploymentContracts
                    .AsNoTracking()
                    .Include(c => c.WorkScheduleUu)
                    .Where(c => c.EmployeeUuid == employeeUuid && c.DeletedAt == null)
                    .Where(c => c.StartDate <= today && (c.EndDate == null || c.EndDate >= today))
                    .OrderByDescending(c => c.StartDate)
                    .Select(c => new
                    {
                        c.Uuid,
                        c.StartDate,
                        c.EndDate,
                        c.SalaryType,
                        c.BaseSalary,
                        c.PayFrequency,
                        c.Currency,
                        c.WorkScheduleUuid,
                        ExpectedStartTime = (TimeOnly?)c.WorkScheduleUu.DayStart,
                        ExpectedEndTime = (TimeOnly?)c.WorkScheduleUu.DayEnd
                    })
                    .FirstOrDefaultAsync();

                return contract is null ? Results.NotFound() : Results.Ok(contract);
            });

            group.MapPost("/", async ( UpsertEmploymentContractDTO dto, ClaimsPrincipal principal, EmploymentContractUseCase app) =>
            {
                var result = await app.Create(dto);
                return Results.Created(
                    $"/api/employment-contracts/{result.Uuid}",
                    result);
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertEmploymentContractDTO dto, EmploymentContractUseCase app) =>
            {
                var success = await app.Update(uuid, dto);
                return success ? Results.Ok() : Results.NotFound();
            });

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, EmploymentContractUseCase app) =>
            {
                var success = await app.Delete(uuid, principal);
                return success ? Results.Ok() : Results.NotFound();
            });
        }
    }
}
