using Aplicacion.DTOs.Payrolls;
using Aplicacion.Services;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class PayslipEndpoints
    {
        public static void MapPayslipEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/payslips")
                              .WithTags(nameof(Payslip))
                              .RequireAuthorization();

            group.MapGet("/mine", async (ClaimsPrincipal principal, Infrastructura.Contexto.TFGContext db, PayslipUseCase app) =>
            {
                var employeeUuid = await ResolveEmployeeUuidAsync(principal, db);
                if (!employeeUuid.HasValue)
                    return Results.BadRequest("error, intentalo mas tarde");

                var data = await app.GetMine(employeeUuid.Value);
                return Results.Ok(data);
            });

            group.MapGet("/mine/{uuid:guid}/detail", async (Guid uuid, ClaimsPrincipal principal, Infrastructura.Contexto.TFGContext db, PayslipUseCase app) =>
            {
                var employeeUuid = await ResolveEmployeeUuidAsync(principal, db);
                if (!employeeUuid.HasValue)
                    return Results.BadRequest("error, intentalo mas tarde");

                var detail = await app.GetMineDetail(employeeUuid.Value, uuid);
                return detail is null ? Results.NotFound() : Results.Ok(detail);
            });

            group.MapGet("/mine/{uuid:guid}/download", async (Guid uuid, ClaimsPrincipal principal, Infrastructura.Contexto.TFGContext db, PayslipUseCase app, IPdfGeneratorService pdfGenerator) =>
            {
                var employeeUuid = await ResolveEmployeeUuidAsync(principal, db);
                if (!employeeUuid.HasValue)
                    return Results.BadRequest("error, intentalo mas tarde");

                var detail = await app.GetMineDetail(employeeUuid.Value, uuid);
                if (detail is null)
                {
                    return Results.NotFound();
                }

                var culture = new CultureInfo("es-CR");
                static string Money(decimal value, CultureInfo c) => value.ToString("C", c);

                var pdfBytes = pdfGenerator.GeneratePdf(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(28);
                        page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                        page.Header().Column(column =>
                        {
                            column.Spacing(4);

                            column.Item().Row(row =>
                            {
                                row.RelativeItem().Column(left =>
                                {
                                    left.Item().Text("KAI Construcciones").Bold().FontSize(18).FontColor("#0C226F");
                                    left.Item().Text("Colilla de Pago").FontSize(12).SemiBold();
                                });

                                row.ConstantItem(200).AlignRight().Column(right =>
                                {
                                    right.Item().Text($"Referencia: {detail.Uuid}").FontSize(9).FontColor(Colors.Grey.Darken1);
                                    right.Item().Text($"Generada: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(9).FontColor(Colors.Grey.Darken1);
                                });
                            });

                            column.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                        });

                        page.Content().Column(column =>
                        {
                            column.Spacing(10);

                            column.Item().Background(Colors.Grey.Lighten4).Padding(8).Row(row =>
                            {
                                row.RelativeItem().Column(c =>
                                {
                                    c.Item().Text($"Colaborador: {detail.EmployeeName}").SemiBold();
                                    c.Item().Text($"Correo: {detail.EmployeeEmail}");
                                });

                                row.RelativeItem().Column(c =>
                                {
                                    c.Item().Text($"Período #: {detail.PeriodNo}").SemiBold();
                                    c.Item().Text($"Rango: {detail.PeriodStartDate:dd/MM/yyyy} - {detail.PeriodEndDate:dd/MM/yyyy}");
                                    c.Item().Text($"Fecha de pago: {detail.PayDate:dd/MM/yyyy}");
                                });
                            });

                            column.Item().Text("Ingresos").Bold().FontSize(12).FontColor("#0C226F");
                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(cols =>
                                {
                                    cols.RelativeColumn(4);
                                    cols.RelativeColumn(1);
                                    cols.RelativeColumn(2);
                                    cols.RelativeColumn(2);
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Concepto").SemiBold();
                                    header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignRight().Text("Unid.").SemiBold();
                                    header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignRight().Text("Tarifa").SemiBold();
                                    header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignRight().Text("Monto").SemiBold();
                                });

                                foreach (var earning in detail.Earnings)
                                {
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(earning.TypeName);
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(earning.Units.ToString("N2"));
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(Money(earning.Rate, culture));
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(Money(earning.Amount, culture));
                                }
                            });

                            column.Item().AlignRight().Text($"Total Ingresos: {Money(detail.GrossEarnings, culture)}").Bold();

                            column.Item().Text("Deducciones").Bold().FontSize(12).FontColor("#0C226F");
                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(cols =>
                                {
                                    cols.RelativeColumn(7);
                                    cols.RelativeColumn(2);
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Concepto").SemiBold();
                                    header.Cell().Background(Colors.Grey.Lighten3).Padding(4).AlignRight().Text("Monto").SemiBold();
                                });

                                foreach (var deduction in detail.Deductions)
                                {
                                    var conceptText = deduction.TypeName;
                                    if (deduction.PercentageRate.HasValue)
                                    {
                                        conceptText = $"{deduction.TypeName} ({deduction.PercentageRate:0.##}%)";
                                    }
                                    
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(conceptText);
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(Money(deduction.Amount, culture));
                                }
                            });

                            column.Item().AlignRight().Text($"Total Deducciones: {Money(detail.TotalDeductions, culture)}").Bold();

                            column.Item().Background("#DCE6F8").Padding(10).Row(row =>
                            {
                                row.RelativeItem().Text("Neto a Pagar").Bold().FontSize(13).FontColor("#0C226F");
                                row.ConstantItem(200).AlignRight().Text(Money(detail.NetPay, culture)).Bold().FontSize(14).FontColor("#0C226F");
                            });
                        });

                        page.Footer().Row(row =>
                        {
                            row.RelativeItem().Text("Documento generado automáticamente por Kai Construcciones S.A").FontSize(8).FontColor(Colors.Grey.Darken1);
                            row.ConstantItem(80).AlignRight().Text(text =>
                            {
                                text.Span("Página ").FontSize(8).FontColor(Colors.Grey.Darken1);
                                text.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Darken1);
                            });
                        });
                    });
                });

                return Results.File(pdfBytes, "application/pdf", $"colilla_{uuid}.pdf");
            });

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

            group.MapPost("/{uuid:guid}/earnings/bonus", async (Guid uuid, AddManualBonusDTO dto, ClaimsPrincipal principal, PayslipUseCase app) =>
            {
                if (!principal.IsInRole("Admin") && !principal.IsInRole("RRHH"))
                    return Results.Forbid();

                try
                {
                    var success = await app.AddManualBonusAsync(uuid, dto.Amount, dto.Units);
                    return success ? Results.Ok() : Results.NotFound();
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(ex.Message);
                }
            });

            group.MapGet("/{uuid:guid}/download", async (Guid uuid, PayslipUseCase app) =>
            {
                var result = await app.Download(uuid);
                return result is not null ? Results.Ok(result) : Results.NotFound();
            });

            group.MapGet("/admin/all", async (Guid? employeeUuidFilter, int? periodNoFilter, PayslipUseCase app) =>
            {
                var data = await app.GetAllForAdmin(employeeUuidFilter, periodNoFilter);
                return Results.Ok(data);
            })
            .RequireAuthorization(policy => policy.RequireRole("RRHH", "Admin"));

            group.MapGet("/admin/{uuid:guid}/detail", async (Guid uuid, PayslipUseCase app) =>
            {
                var detail = await app.GetDetailForAdmin(uuid);
                return detail is null ? Results.NotFound() : Results.Ok(detail);
            })
            .RequireAuthorization(policy => policy.RequireRole("RRHH", "Admin"));
        }

        private static async Task<Guid?> ResolveEmployeeUuidAsync(ClaimsPrincipal principal, Infrastructura.Contexto.TFGContext db)
        {
            var employeeClaim = principal.FindFirst("EmployeeUuid")?.Value;
            if (Guid.TryParse(employeeClaim, out var employeeUuid) && employeeUuid != Guid.Empty)
                return employeeUuid;

            var accountClaim = principal.FindFirst("AccountUuid")?.Value;
            if (!Guid.TryParse(accountClaim, out var accountUuid) || accountUuid == Guid.Empty)
                return null;

            var resolvedEmployeeUuid = await db.Accounts
                .Where(a => a.Uuid == accountUuid && a.DeletedAt == null)
                .Select(a => (Guid?)a.EmployeeUuid)
                .FirstOrDefaultAsync();

            if (!resolvedEmployeeUuid.HasValue || resolvedEmployeeUuid.Value == Guid.Empty)
                return null;

            return resolvedEmployeeUuid.Value;
        }
    }
}
