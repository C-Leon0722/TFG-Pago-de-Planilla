using ApiBackend.Helpers;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints.New;

public static class RequestsEndpoints
{
    private const string DirectorRoleUuid = "019b6ccb-2ae4-79fe-afbf-7edd58a906cd";

    public static void MapRequestsEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/requests/my", async (ClaimsPrincipal user, TFGContext db) =>
        {
            var employeeUuid = await ResolveEmployeeUuidAsync(user, db);
            if (employeeUuid is null) return Results.Ok(new { LeaveRequests = new List<LeaveRequest>(), OvertimeRequests = new List<OvertimeRequest>() });

            var leave = await db.LeaveRequests.Include(x => x.LeaveTypeUu)
                .Where(x => x.EmployeeUuid == employeeUuid).OrderByDescending(x => x.CreatedAt).ToListAsync();
            var ot = await db.OvertimeRequests.Where(x => x.EmployeeUuid == employeeUuid)
                .OrderByDescending(x => x.CreatedAt).ToListAsync();
            return Results.Ok(new { LeaveRequests = leave, OvertimeRequests = ot });
        });

        routes.MapPost("/api/requests/vacation", (SimpleLeaveRequestDto dto, ClaimsPrincipal user, TFGContext db) => CreateLeave(dto, user, db, "vacation"));
        routes.MapPost("/api/requests/permission", (SimpleLeaveRequestDto dto, ClaimsPrincipal user, TFGContext db) => CreateLeave(dto, user, db, "permission"));
        routes.MapPost("/api/requests/disability", (SimpleLeaveRequestDto dto, ClaimsPrincipal user, TFGContext db) => CreateLeave(dto, user, db, "disability"));

        routes.MapPost("/api/requests/overtime", async (OvertimeCreateDto dto, ClaimsPrincipal user, TFGContext db) =>
        {
            if (!PayrollPeriodHelper.IsBeforeCutoff(DateTime.UtcNow)) return Results.BadRequest("Fuera de tiempo: cierre de período a menos de 24 horas.");
            var employeeUuid = await ResolveEmployeeUuidAsync(user, db);
            if (employeeUuid is null) return Results.BadRequest("No fue posible identificar al colaborador.");

            var overtime = new OvertimeRequest
            {
                Uuid = Guid.NewGuid(), EmployeeUuid = employeeUuid.Value, RequestDate = DateOnly.FromDateTime(dto.WorkDate),
                HoursRequested = dto.HoursRequested, Status = "Pending", CreatedAt = DateTime.UtcNow
            };
            db.OvertimeRequests.Add(overtime); await db.SaveChangesAsync(); return Results.Ok(overtime);
        });

        routes.MapGet("/api/approvals/pending", async (ClaimsPrincipal user, TFGContext db) =>
        {
            var dept = await ResolveDirectorDepartmentAsync(user, db);
            if (dept is null) return Results.Ok(new List<LeaveRequest>());

            var pending = await db.LeaveRequests.Include(x => x.EmployeeUu).ThenInclude(x => x.PersonUu)
                .Include(x => x.LeaveTypeUu)
                .Where(x => x.Status == "Pending" && x.EmployeeUu.DepartmentUuid == dept)
                .OrderByDescending(x => x.CreatedAt).ToListAsync();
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
        var employeeUuid = await ResolveEmployeeUuidAsync(user, db);
        if (employeeUuid is null) return Results.BadRequest("No fue posible identificar al colaborador.");

        var req = new LeaveRequest
        {
            Uuid = Guid.NewGuid(), EmployeeUuid = employeeUuid.Value, LeaveTypeUuid = lt.Uuid,
            StartDate = DateOnly.FromDateTime(dto.StartDate), EndDate = DateOnly.FromDateTime(dto.EndDate),
            TotalDays = Math.Max(1, (decimal)(dto.EndDate.Date - dto.StartDate.Date).TotalDays + 1),
            Reason = dto.Reason, Status = "Pending", CreatedAt = DateTime.UtcNow
        };
        db.LeaveRequests.Add(req); await db.SaveChangesAsync(); return Results.Ok(req);
    }

    private static async Task<LeaveRequest?> GetDirectorScopedLeave(Guid uuid, ClaimsPrincipal user, TFGContext db)
    {
        var dept = await ResolveDirectorDepartmentAsync(user, db);
        if (dept is null) return null;

        return await db.LeaveRequests.Include(x => x.EmployeeUu)
            .FirstOrDefaultAsync(x => x.Uuid == uuid && x.EmployeeUu.DepartmentUuid == dept);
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

    private static async Task<Guid?> ResolveDirectorDepartmentAsync(ClaimsPrincipal user, TFGContext db)
    {
        var role = user.FindFirst(ClaimTypes.Role)?.Value?.ToLowerInvariant();
        if (role != DirectorRoleUuid) return null;

        var deptClaim = user.FindFirst("DepartmentUuid")?.Value;
        if (Guid.TryParse(deptClaim, out var deptFromClaim)) return deptFromClaim;

        var accountClaim = user.FindFirst("AccountUuid")?.Value;
        if (!Guid.TryParse(accountClaim, out var accountUuid)) return null;

        return await db.Accounts.Include(x => x.EmployeeUu)
            .Where(x => x.Uuid == accountUuid)
            .Select(x => (Guid?)x.EmployeeUu.DepartmentUuid)
            .FirstOrDefaultAsync();
    }

    public record SimpleLeaveRequestDto(DateTime StartDate, DateTime EndDate, string Reason);
    public record OvertimeCreateDto(DateTime WorkDate, decimal HoursRequested);
    public record ApprovalActionDto(string Comment);
}
