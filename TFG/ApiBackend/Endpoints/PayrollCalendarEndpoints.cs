using Aplicacion.DTOs.Payrolls;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class PayrollCalendarEndpoints
    {
        public static void MapPayrollCalendarEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/payroll-calendars")
                              .WithTags(nameof(PayrollCalendar));

            group.MapGet("/", async (TFGContext db) =>
                Results.Ok(await db.PayrollCalendars.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync()));

            group.MapGet("/company/{companyUuid:guid}", async (Guid companyUuid, PayrollCalendarUseCase payrollCalendarUseCase) =>
                Results.Ok(await payrollCalendarUseCase.GetByCompany(companyUuid)));

            group.MapGet("/{uuid:guid}", async (Guid uuid, PayrollCalendarUseCase payrollCalendarUseCase) =>
            {
                var result = await payrollCalendarUseCase.GetByUuid(uuid);
                return result is PayrollCalendar pc ? Results.Ok(pc) : Results.NotFound();
            });

            group.MapPost("/", async (UpsertPayrollCalendarDTO dto, PayrollCalendarUseCase payrollCalendarUseCase) =>
            {
                var result = await payrollCalendarUseCase.Create(dto);
                return Results.Created($"/api/payroll-calendars/{result.Uuid}", result);
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertPayrollCalendarDTO dto, PayrollCalendarUseCase payrollCalendarUseCase) =>
                await payrollCalendarUseCase.Update(uuid, dto) ? Results.Ok() : Results.NotFound());

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, PayrollCalendarUseCase payrollCalendarUseCase) =>
                await payrollCalendarUseCase.Delete(uuid, principal) ? Results.Ok() : Results.NotFound());
        }
    }
}
