using Aplicacion.DTOs.Payrolls;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class PayrollPeriodEndpoints
    {
        public static void MapPayrollPeriodEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/payroll-periods")
                              .WithTags(nameof(PayrollPeriod));

            group.MapGet("/", async (TFGContext db) =>
                Results.Ok(await db.PayrollPeriods.AsNoTracking().OrderByDescending(x => x.StartDate).ToListAsync()));

            group.MapGet("/calendar/{calendarUuid:guid}", async (Guid calendarUuid, PayrollPeriodUseCase payrollPeriodUseCase) =>
                Results.Ok(await payrollPeriodUseCase.GetByCalendar(calendarUuid)));

            group.MapGet("/{uuid:guid}", async (Guid uuid, PayrollPeriodUseCase payrollPeriodUseCase) =>
            {
                var result = await payrollPeriodUseCase.GetByUuid(uuid);
                return result is PayrollPeriod pp ? Results.Ok(pp) : Results.NotFound();
            });

            group.MapPost("/", async (CreatePayrollPeriodDTO dto, PayrollPeriodUseCase payrollPeriodUseCase) =>
            {
                var result = await payrollPeriodUseCase.Create(dto);
                return Results.Created($"/api/payroll-periods/{result.Uuid}", result);
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, CreatePayrollPeriodDTO dto, PayrollPeriodUseCase payrollPeriodUseCase) =>
                await payrollPeriodUseCase.Update(uuid, dto) ? Results.Ok() : Results.NotFound());

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, PayrollPeriodUseCase payrollPeriodUseCase) =>
                await payrollPeriodUseCase.Delete(uuid, principal) ? Results.Ok() : Results.NotFound());
        }
    }
}
