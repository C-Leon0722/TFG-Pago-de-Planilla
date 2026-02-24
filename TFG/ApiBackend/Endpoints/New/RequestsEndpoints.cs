using ApiBackend.Helpers;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints.New;

public static class RequestsEndpoints
{
    public static void MapRequestsEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/requests/my", async (ClaimsPrincipal user, TFGContext db) =>
        {
            var employeeUuid = user.GetEmployeeUuid();
            var leave = await db.LeaveRequests.Where(x => x.EmployeeUuid == employeeUuid).ToListAsync();
            var ot = await db.OvertimeRequests.Where(x => x.EmployeeUuid == employeeUuid).ToListAsync();
            return Results.Ok(new { LeaveRequests = leave, OvertimeRequests = ot });
        });

        routes.MapPost("/api/requests/vacation", (SimpleLeaveRequestDto dto, ClaimsPrincipal user, TFGContext db) => CreateLeave(dto, user, db, "vacation"));
        routes.MapPost("/api/requests/permission", (SimpleLeaveRequestDto dto, ClaimsPrincipal user, TFGContext db) => CreateLeave(dto, user, db, "permission"));
        routes.MapPost("/api/requests/disability", (SimpleLeaveRequestDto dto, ClaimsPrincipal user, TFGContext db) => CreateLeave(dto, user, db, "disability"));

        routes.MapPost("/api/requests/overtime", async (OvertimeCreateDto dto, ClaimsPrincipal user, TFGContext db) =>
        {
            if (!PayrollPeriodHelper.IsBeforeCutoff(DateTime.UtcNow)) return Results.BadRequest("Fuera de tiempo: cierre de período a menos de 24 horas.");
            var overtime = new OvertimeRequest
            {
                Uuid = Guid.NewGuid(), EmployeeUuid = user.GetEmployeeUuid(), RequestDate = DateOnly.FromDateTime(dto.WorkDate),
                HoursRequested = dto.HoursRequested, Status = "Pending", CreatedAt = DateTime.UtcNow
            };
            db.OvertimeRequests.Add(overtime); await db.SaveChangesAsync(); return Results.Ok(overtime);
        });

        routes.MapGet("/api/approvals/pending", async (ClaimsPrincipal user, TFGContext db) =>
        {
            var account = await db.Accounts.Include(a => a.EmployeeUu).FirstOrDefaultAsync(a => a.Uuid == user.GetAccountUuid());
            if (account?.EmployeeUu?.DepartmentUuid is null) return Results.Ok(new List<LeaveRequest>());
            var dept = account.EmployeeUu.DepartmentUuid;
            var pending = await db.LeaveRequests.Include(x => x.EmployeeUu).Where(x => x.Status == "Pending" && x.EmployeeUu.DepartmentUuid == dept).ToListAsync();
            return Results.Ok(pending);
        });

        routes.MapPost("/api/approvals/{uuid:guid}/approve", async (Guid uuid, ApprovalActionDto dto, ClaimsPrincipal user, TFGContext db) =>
        {
            var req = await GetDirectorScopedLeave(uuid, user, db); if (req is null) return Results.NotFound();
            req.Status = "Approved"; req.ApprovedAt = DateTime.UtcNow; req.ApprovedBy = dto.Comment; await db.SaveChangesAsync(); return Results.Ok();
        });
        routes.MapPost("/api/approvals/{uuid:guid}/reject", async (Guid uuid, ApprovalActionDto dto, ClaimsPrincipal user, TFGContext db) =>
        {
            var req = await GetDirectorScopedLeave(uuid, user, db); if (req is null) return Results.NotFound();
            req.Status = "Rejected"; req.ApprovedAt = DateTime.UtcNow; req.ApprovedBy = dto.Comment; await db.SaveChangesAsync(); return Results.Ok();
        });
    }

    private static async Task<IResult> CreateLeave(SimpleLeaveRequestDto dto, ClaimsPrincipal user, TFGContext db, string typeCode)
    {
        if (!PayrollPeriodHelper.IsBeforeCutoff(DateTime.UtcNow)) return Results.BadRequest("Fuera de tiempo: cierre de período a menos de 24 horas.");
        var lt = await db.LeaveTypes.FirstOrDefaultAsync(x => x.Code == typeCode || x.Name.ToLower() == typeCode);
        if (lt is null) return Results.BadRequest("Tipo no configurado");
        var req = new LeaveRequest
        {
            Uuid = Guid.NewGuid(), EmployeeUuid = user.GetEmployeeUuid(), LeaveTypeUuid = lt.Uuid,
            StartDate = DateOnly.FromDateTime(dto.StartDate), EndDate = DateOnly.FromDateTime(dto.EndDate),
            TotalDays = Math.Max(1, (decimal)(dto.EndDate.Date - dto.StartDate.Date).TotalDays + 1),
            Reason = dto.Reason, Status = "Pending", CreatedAt = DateTime.UtcNow
        };
        db.LeaveRequests.Add(req); await db.SaveChangesAsync(); return Results.Ok(req);
    }

    private static async Task<LeaveRequest?> GetDirectorScopedLeave(Guid uuid, ClaimsPrincipal user, TFGContext db)
    {
        var account = await db.Accounts.Include(a => a.EmployeeUu).FirstOrDefaultAsync(a => a.Uuid == user.GetAccountUuid());
        var dept = account?.EmployeeUu?.DepartmentUuid;
        return await db.LeaveRequests.Include(x => x.EmployeeUu).FirstOrDefaultAsync(x => x.Uuid == uuid && dept != null && x.EmployeeUu.DepartmentUuid == dept);
    }

    public record SimpleLeaveRequestDto(DateTime StartDate, DateTime EndDate, string Reason);
    public record OvertimeCreateDto(DateTime WorkDate, decimal HoursRequested);
    public record ApprovalActionDto(string Comment);
}
