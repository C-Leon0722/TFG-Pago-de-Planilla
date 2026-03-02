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
            Guid? departmentUuid,
            Guid? employeeUuid,
            ClaimsPrincipal principal,
            TFGContext db,
            ReportUseCase reportUseCase) =>
        {
            if (!CanAccessReports(principal))
                return Results.Forbid();

            var employee = await db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Uuid == principal.GetEmployeeUuid());

            if (employee is null)
                return Results.BadRequest("No se pudo determinar la compañía.");

            var data = await reportUseCase.GetAttendanceReportAsync(employee.CompanyUuid, fromDate, toDate, departmentUuid, employeeUuid);
            return Results.Ok(data);
        })
        .WithName("GetAttendanceReport");

        group.MapGet("/attendance-late", async (
            DateOnly fromDate,
            DateOnly toDate,
            Guid? departmentUuid,
            Guid? employeeUuid,
            ClaimsPrincipal principal,
            TFGContext db,
            ReportUseCase reportUseCase) =>
        {
            if (!CanAccessReports(principal))
                return Results.Forbid();

            var employee = await db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Uuid == principal.GetEmployeeUuid());

            if (employee is null)
                return Results.BadRequest("No se pudo determinar la compañía.");

            var data = await reportUseCase.GetLateEntriesByEmployeeReportAsync(employee.CompanyUuid, fromDate, toDate, departmentUuid, employeeUuid);
            return Results.Ok(data);
        })
        .WithName("GetLateAttendanceReport");

        group.MapGet("/leave-requests", async (
            DateOnly fromDate,
            DateOnly toDate,
            string? status,
            ClaimsPrincipal principal,
            TFGContext db,
            ReportUseCase reportUseCase) =>
        {
            if (!CanAccessReports(principal))
                return Results.Forbid();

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
            if (!CanAccessReports(principal))
                return Results.Forbid();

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

        group.MapGet("/payroll-payslips", async (
            ClaimsPrincipal principal,
            TFGContext db,
            ReportUseCase reportUseCase) =>
        {
            if (!CanAccessReports(principal))
                return Results.Forbid();

            var employeeUuid = principal.GetEmployeeUuid();
            var companyUuid = await db.Employees
                .Where(e => e.Uuid == employeeUuid)
                .Select(e => e.CompanyUuid)
                .FirstOrDefaultAsync();

            if (companyUuid == Guid.Empty)
                return Results.BadRequest("No se pudo determinar la compañía.");

            var data = await reportUseCase.GetPayrollPayslipReportAsync(companyUuid);
            return Results.Ok(data);
        })
        .WithName("GetPayrollPayslipReport");
    }

    private static bool CanAccessReports(ClaimsPrincipal principal)
        => principal.IsInRole("Admin") || principal.IsInRole("RRHH") || principal.IsInRole("Director");
}
