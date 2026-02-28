using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApiBackend.Endpoints
{
    public static class PayrollRunEndpoints
    {
        public static void MapPayrollRunEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/payroll-runs")
                              .WithTags(nameof(PayrollRun));

            group.MapGet("/", async (TFGContext db) =>
                Results.Ok(await db.PayrollRuns.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync()));

            group.MapPost("/execute/{periodUuid:guid}", async (Guid periodUuid, [FromServices] PayrollUseCase app) =>
                await app.ExecutePayroll(periodUuid)
                    ? Results.Ok()
                    : Results.BadRequest("No se pudo ejecutar la planilla"));

            group.MapGet("/period/{periodUuid:guid}", async (Guid periodUuid, TFGContext db) =>
                Results.Ok(await db.PayrollRuns
                    .Where(r => r.PeriodUuid == periodUuid)
                    .OrderByDescending(r => r.RunNo)
                    .ToListAsync()));
        }
    }
}
