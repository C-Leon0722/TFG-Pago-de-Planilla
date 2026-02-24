using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Security.Claims;

namespace ApiBackend.Endpoints.New;

public static class PayslipV2Endpoints
{
    public static void MapPayslipV2Endpoints(this IEndpointRouteBuilder routes)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        routes.MapGet("/api/payslips/my", async (ClaimsPrincipal user, TFGContext db) =>
        {
            var employeeUuid = user.GetEmployeeUuid();
            var payslips = await db.Payslips.Where(x => x.EmployeeUuid == employeeUuid).OrderByDescending(x => x.CreatedAt).ToListAsync();
            return Results.Ok(payslips);
        });

        routes.MapGet("/api/payslips/{uuid:guid}/pdf", async (Guid uuid, ClaimsPrincipal user, TFGContext db) =>
        {
            var employeeUuid = user.GetEmployeeUuid();
            var payslip = await db.Payslips.Include(x => x.PayslipEarnings).ThenInclude(x => x.EarningTypeUu)
                .Include(x => x.PayslipDeductions).ThenInclude(x => x.DeductionTypeUu)
                .Include(x => x.EmployeeUu).ThenInclude(x => x.PersonUu)
                .Include(x => x.PayrollRunUu).ThenInclude(x => x.PeriodUu)
                .FirstOrDefaultAsync(x => x.Uuid == uuid && x.EmployeeUuid == employeeUuid);
            if (payslip is null) return Results.NotFound();

            var bytes = Document.Create(c =>
            {
                c.Page(p =>
                {
                    p.Margin(20);
                    p.Content().Column(col =>
                    {
                        col.Item().Text("Colilla quincenal - Kai Construcciones").FontSize(18).Bold();
                        col.Item().Text($"Colaborador: {payslip.EmployeeUu.PersonUu?.FirstName} {payslip.EmployeeUu.PersonUu?.LastName}");
                        col.Item().Text($"Periodo: {payslip.PayrollRunUu.PeriodUu?.StartDate} - {payslip.PayrollRunUu.PeriodUu?.EndDate}");
                        col.Item().Text($"Salario base/bruto: {payslip.GrossEarnings:C}");
                        col.Item().Text($"Deducciones total: {payslip.TotalDeductions:C}");
                        col.Item().Text($"Neto: {(payslip.GrossEarnings - payslip.TotalDeductions):C}");
                        col.Item().Text($"Fecha emisión: {DateTime.UtcNow:yyyy-MM-dd}");
                    });
                });
            }).GeneratePdf();

            return Results.File(bytes, "application/pdf", $"colilla-{uuid}.pdf");
        });
    }
}
