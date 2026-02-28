using Aplicacion.DTOs.Reports;
using Aplicacion.UseCases;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints;

public static class ReportEndpoints
{
    public static void MapReportEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/reports")
            .WithTags("Reports")
            .RequireAuthorization();

        group.MapGet("/attendance", async (
            DateOnly fromDate,
            DateOnly toDate,
            ClaimsPrincipal principal,
            TFGContext db,
            ReportUseCase reportUseCase) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();
            var companyUuid = await db.Employees
                .Where(e => e.Uuid == employeeUuid)
                .Select(e => e.CompanyUuid)
                .FirstOrDefaultAsync();

            if (companyUuid == Guid.Empty)
                return Results.BadRequest("No se pudo determinar la compañía.");

            var data = await reportUseCase.GetAttendanceReportAsync(companyUuid, fromDate, toDate);
            return Results.Ok(data);
        })
        .WithName("GetAttendanceReport");

        group.MapGet("/leave-requests", async (
            DateOnly fromDate,
            DateOnly toDate,
            string? status,
            ClaimsPrincipal principal,
            TFGContext db,
            ReportUseCase reportUseCase) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();
            var companyUuid = await db.Employees
                .Where(e => e.Uuid == employeeUuid)
                .Select(e => e.CompanyUuid)
                .FirstOrDefaultAsync();

            if (companyUuid == Guid.Empty)
                return Results.BadRequest("No se pudo determinar la compañía.");

            var data = await reportUseCase.GetLeaveRequestReportAsync(companyUuid, fromDate, toDate, status);
            return Results.Ok(data);
        })
        .WithName("GetLeaveRequestReport");

        group.MapGet("/payroll", async (
            ClaimsPrincipal principal,
            TFGContext db,
            ReportUseCase reportUseCase) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();
            var companyUuid = await db.Employees
                .Where(e => e.Uuid == employeeUuid)
                .Select(e => e.CompanyUuid)
                .FirstOrDefaultAsync();

            if (companyUuid == Guid.Empty)
                return Results.BadRequest("No se pudo determinar la compañía.");

            var data = await reportUseCase.GetPayrollReportAsync(companyUuid);
            return Results.Ok(data);
        })
        .WithName("GetPayrollReport");
    }
}
