using Aplicacion.UseCases;
using Dominio.Entidades;

namespace ApiBackend.Endpoints
{
    public static class PayslipEndpoints
    {
        public static void MapPayslipEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/payslips")
                              .WithTags(nameof(Payslip));

            group.MapGet("/employee/{employeeUuid:guid}", async (Guid employeeUuid, PayslipUseCase app) =>
                Results.Ok(await app.GetByEmployee(employeeUuid)));

            group.MapGet("/{uuid:guid}", async (Guid uuid, PayslipUseCase app) =>
            {
                var result = await app.GetByUuid(uuid);
                return result is Payslip p ? Results.Ok(p) : Results.NotFound();
            });

            group.MapGet("/{uuid:guid}/detail", async (Guid uuid, PayslipUseCase app) =>
            {
                var result = await app.GetDetail(uuid);
                return result is Payslip p ? Results.Ok(p) : Results.NotFound();
            });

            group.MapGet("/{uuid:guid}/download", async (Guid uuid, PayslipUseCase app) =>
            {
                var result = await app.Download(uuid);
                return result is not null ? Results.Ok(result) : Results.NotFound();
            });
        }
    }
}
