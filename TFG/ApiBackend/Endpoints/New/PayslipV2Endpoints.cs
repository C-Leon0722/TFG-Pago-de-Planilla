using Infrastructura.Contexto;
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
            var employeeUuid = await ResolveEmployeeUuidAsync(user, db);
            if (employeeUuid is null) return Results.Ok(new List<object>());

            var payslips = await db.Payslips.Include(x => x.PayrollRunUu).ThenInclude(x => x.PeriodUu)
                .Where(x => x.EmployeeUuid == employeeUuid).OrderByDescending(x => x.CreatedAt)
                .Select(x => new
                {
                    x.Uuid,
                    x.GrossEarnings,
                    x.TotalDeductions,
                    Net = x.GrossEarnings - x.TotalDeductions,
                    x.CreatedAt,
                    PeriodStart = x.PayrollRunUu.PeriodUu.StartDate,
                    PeriodEnd = x.PayrollRunUu.PeriodUu.EndDate,
                    Status = "Publicado"
                })
                .ToListAsync();
            return Results.Ok(payslips);
        });

        routes.MapGet("/api/payslips/{uuid:guid}", async (Guid uuid, ClaimsPrincipal user, TFGContext db) =>
        {
            var employeeUuid = await ResolveEmployeeUuidAsync(user, db);
            if (employeeUuid is null) return Results.NotFound();

            var payslip = await db.Payslips.Include(x => x.PayslipEarnings).ThenInclude(x => x.EarningTypeUu)
                .Include(x => x.PayslipDeductions).ThenInclude(x => x.DeductionTypeUu)
                .Include(x => x.PayrollRunUu).ThenInclude(x => x.PeriodUu)
                .FirstOrDefaultAsync(x => x.Uuid == uuid && x.EmployeeUuid == employeeUuid);

            return payslip is null ? Results.NotFound() : Results.Ok(payslip);
        });

        routes.MapGet("/api/payslips/{uuid:guid}/pdf", async (Guid uuid, ClaimsPrincipal user, TFGContext db) =>
        {
            var employeeUuid = await ResolveEmployeeUuidAsync(user, db);
            if (employeeUuid is null) return Results.NotFound();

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
                    p.DefaultTextStyle(t => t.FontSize(10));
                    p.Content().Column(col =>
                    {
                        col.Spacing(8);
                        col.Item().Text("Colilla quincenal - Kai Construcciones").FontSize(18).Bold();
                        col.Item().Text($"Colaborador: {payslip.EmployeeUu.PersonUu?.FirstName} {payslip.EmployeeUu.PersonUu?.LastName}");
                        col.Item().Text($"Periodo: {payslip.PayrollRunUu.PeriodUu?.StartDate:yyyy-MM-dd} - {payslip.PayrollRunUu.PeriodUu?.EndDate:yyyy-MM-dd}");
                        col.Item().Text($"Fecha emisión: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
                        col.Item().LineHorizontal(1);
                        col.Item().Text("Ingresos").SemiBold();
                        foreach (var e in payslip.PayslipEarnings)
                            col.Item().Text($"- {e.EarningTypeUu?.Name ?? "Ingreso"}: {e.Amount:C}");

                        col.Item().Text("Deducciones").SemiBold();
                        foreach (var d in payslip.PayslipDeductions)
                            col.Item().Text($"- {d.DeductionTypeUu?.Name ?? "Deducción"}: {d.Amount:C}");

                        col.Item().LineHorizontal(1);
                        col.Item().Text($"Salario base / bruto: {payslip.GrossEarnings:C}").Bold();
                        col.Item().Text($"Deducciones total: {payslip.TotalDeductions:C}").Bold();
                        col.Item().Text($"Neto: {(payslip.GrossEarnings - payslip.TotalDeductions):C}").FontSize(12).Bold();
                    });
                });
            }).GeneratePdf();

            return Results.File(bytes, "application/pdf", $"colilla-{uuid}.pdf");
        });
    }

    private static async Task<Guid?> ResolveEmployeeUuidAsync(ClaimsPrincipal user, TFGContext db)
    {
        var employeeClaim = user.FindFirst("EmployeeUuid")?.Value;
        if (Guid.TryParse(employeeClaim, out var employeeUuid)) return employeeUuid;

        var accountClaim = user.FindFirst("AccountUuid")?.Value;
        if (Guid.TryParse(accountClaim, out var accountUuid))
            return await db.Accounts.Where(x => x.Uuid == accountUuid).Select(x => (Guid?)x.EmployeeUuid).FirstOrDefaultAsync();

        return null;
    }
}
