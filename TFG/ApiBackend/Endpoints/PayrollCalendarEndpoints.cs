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

            group.MapGet("/company/{companyUuid:guid}", async (Guid companyUuid, PayrollCalendarUseCase app) =>
                Results.Ok(await app.GetByCompany(companyUuid)));

            group.MapGet("/{uuid:guid}", async (Guid uuid, PayrollCalendarUseCase app) =>
            {
                var result = await app.GetByUuid(uuid);
                return result is PayrollCalendar pc ? Results.Ok(pc) : Results.NotFound();
            });

            group.MapPost("/", async (UpsertPayrollCalendarDTO dto, PayrollCalendarUseCase app) =>
            {
                var result = await app.Create(dto);
                return Results.Created($"/api/payroll-calendars/{result.Uuid}", result);
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertPayrollCalendarDTO dto, PayrollCalendarUseCase app) =>
                await app.Update(uuid, dto) ? Results.Ok() : Results.NotFound());

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, PayrollCalendarUseCase app) =>
                await app.Delete(uuid, principal) ? Results.Ok() : Results.NotFound());
        }
    }
}
