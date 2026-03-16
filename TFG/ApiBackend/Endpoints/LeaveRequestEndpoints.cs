using Aplicacion.DTOs.Employee.LeaveRequested;
using Aplicacion.Services;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints;

public static class LeaveRequestEndpoints
{
    public static void MapLeaveRequestEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes
            .MapGroup("/api/leave-requests")
            .WithTags("LeaveRequests")
            .RequireAuthorization();


        // Solicitar vacaciones
        group.MapPost("/vacation", async (CreateLeaveRequestDTO dto, ClaimsPrincipal principal, LeaveRequestUseCase app) =>
        {
            try
            {
                var employeeUuid = principal.GetEmployeeUuid();

                var success = await app.RequestVacations(employeeUuid, dto);

                return success ? Results.Ok() : Results.BadRequest("No se pudo crear la solicitud");
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(ex.Message);
            }
            catch
            {
                return Results.BadRequest(UserFriendlyErrorMessages.OperationFailed);
            }
        })
        .WithName("RequestVacations");

        // Solicitar incapacidad
        group.MapPost("/incapacity", async (CreateLeaveRequestIncapacityDTO dto, ClaimsPrincipal principal, LeaveRequestUseCase app) =>
        {
            try
            {
                var employeeUuid = principal.GetEmployeeUuid();

                var success = await app.RequestIncapacity(employeeUuid, dto);

                return success ? Results.Ok() : Results.BadRequest("Solicitud de incapacidad inválida");
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(ex.Message);
            }
            catch
            {
                return Results.BadRequest(UserFriendlyErrorMessages.OperationFailed);
            }
        });

        // Ver mis solicitudes
        group.MapGet("/mine", async (ClaimsPrincipal principal, Guid? leaveTypeUuid, LeaveRequestUseCase app, TFGContext db) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();

            List<LeaveRequest> data;

            if (leaveTypeUuid is null)
            {
                data = await app.GetEmployeeRequests(employeeUuid);
            }
            else
            {
                data = await app.GetEmployeeRequests(employeeUuid, leaveTypeUuid.Value);
            }

            var approverIds = data
                .Select(x => x.ApprovedBy)
                .Where(x => Guid.TryParse(x, out _))
                .Select(Guid.Parse)
                .Distinct()
                .ToList();

            var approverNamesById = new Dictionary<Guid, string>();

            if (approverIds.Count > 0)
            {
                var peopleNames = await db.People
                    .AsNoTracking()
                    .Where(p => approverIds.Contains(p.Uuid))
                    .Select(p => new
                    {
                        p.Uuid,
                        FullName = $"{p.FirstName} {p.LastName}".Trim()
                    })
                    .ToListAsync();

                foreach (var item in peopleNames)
                {
                    approverNamesById[item.Uuid] = item.FullName;
                }

                var accountNames = await db.Accounts
                    .AsNoTracking()
                    .Where(a => approverIds.Contains(a.Uuid))
                    .Select(a => new
                    {
                        a.Uuid,
                        FullName = $"{a.PersonUu!.FirstName} {a.PersonUu.LastName}".Trim()
                    })
                    .ToListAsync();

                foreach (var item in accountNames)
                {
                    if (!approverNamesById.ContainsKey(item.Uuid))
                    {
                        approverNamesById[item.Uuid] = item.FullName;
                    }
                }
            }

            var response = data.Select(x =>
            {
                var approvedByName = string.Empty;

                if (string.Equals(x.ApprovedBy, "SYSTEM_SEED", StringComparison.OrdinalIgnoreCase))
                {
                    approvedByName = "Sistema";
                }
                else if (Guid.TryParse(x.ApprovedBy, out var approverUuid) && approverNamesById.TryGetValue(approverUuid, out var fullName))
                {
                    approvedByName = fullName;
                }

                return new
                {
                    x.Uuid,
                    x.EmployeeUuid,
                    x.LeaveTypeUuid,
                    x.StartDate,
                    x.EndDate,
                    x.TotalDays,
                    x.Reason,
                    x.Status,
                    x.CreatedAt,
                    x.ApprovedAt,
                    x.ApprovedBy,
                    ApprovedByName = approvedByName
                };
            });

            return Results.Ok(response);
        })
        .WithName("GetMyLeaveRequests");

        group.MapGet("/vacation-balance", async (ClaimsPrincipal principal, LeaveRequestUseCase app) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();
            var balance = await app.GetVacationBalance(employeeUuid);
            return Results.Ok(balance);
        })
        .WithName("GetMyVacationBalance");

        // Ver solicitudes pendientes para director
        group.MapGet("/pending", async (ClaimsPrincipal principal, TFGContext db, LeaveRequestUseCase app, OvertimeUseCase overtimeApp) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();

            if (principal.IsInRole("Director"))
            {
                var leaveData = await app.GetPendingForDirector(employeeUuid);
                var overtimeData = await overtimeApp.GetPendingForDirector(employeeUuid);
                var combined = leaveData.Concat(overtimeData)
                    .OrderByDescending(x => x.CreatedAt)
                    .ToList();

                return Results.Ok(combined);
            }

            if (principal.IsInRole("Admin") || principal.IsInRole("RRHH"))
            {
                var companyUuid = await db.Employees
                    .Where(e => e.Uuid == employeeUuid)
                    .Select(e => e.CompanyUuid)
                    .FirstOrDefaultAsync();

                if (companyUuid == Guid.Empty)
                    return Results.BadRequest("No se pudo determinar la compañía.");

                var leaveData = await app.GetPendingByCompany(companyUuid);
                var overtimeData = await overtimeApp.GetPendingByCompany(companyUuid);
                var combined = leaveData.Concat(overtimeData)
                    .OrderByDescending(x => x.CreatedAt)
                    .ToList();

                return Results.Ok(combined);
            }

            return Results.Forbid();
        })
        .WithName("GetPendingLeaveRequestsForDirector");

        // Ver historial de solicitudes para director
        group.MapGet("/history", async (ClaimsPrincipal principal, TFGContext db, LeaveRequestUseCase app, OvertimeUseCase overtimeApp) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();

            if (principal.IsInRole("Director"))
            {
                var leaveData = await app.GetHistoryForDirector(employeeUuid);
                var overtimeData = await overtimeApp.GetHistoryForDirector(employeeUuid);
                var combined = leaveData.Concat(overtimeData)
                    .OrderByDescending(x => x.ApprovedAt ?? x.CreatedAt)
                    .ToList();

                return Results.Ok(combined);
            }

            if (principal.IsInRole("Admin") || principal.IsInRole("RRHH"))
            {
                var companyUuid = await db.Employees
                    .Where(e => e.Uuid == employeeUuid)
                    .Select(e => e.CompanyUuid)
                    .FirstOrDefaultAsync();

                if (companyUuid == Guid.Empty)
                    return Results.BadRequest("No se pudo determinar la compañía.");

                var leaveData = await app.GetHistoryByCompany(companyUuid);
                var overtimeData = await overtimeApp.GetHistoryByCompany(companyUuid);
                var combined = leaveData.Concat(overtimeData)
                    .OrderByDescending(x => x.ApprovedAt ?? x.CreatedAt)
                    .ToList();

                return Results.Ok(combined);
            }

            return Results.Forbid();
        })
        .WithName("GetLeaveRequestsHistoryForDirector");

        // Ver solicitudes de la empresa
        group.MapGet("/company", async (Guid companyUuid, Guid? leaveTypeUuid, LeaveRequestUseCase app) =>
        {

            List<LeaveRequest> data;
            if (leaveTypeUuid is not null)
            {
                data = await app.GetByCompany(companyUuid, leaveTypeUuid.Value);
            }
            else
            {
                data = await app.GetByCompany(companyUuid);
            }

            return Results.Ok(data);
        })
        .WithName("GetCompanyLeaveRequests");

        group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, LeaveRequestUseCase app) =>
        {
            var deleted = await app.DeletePending(uuid, principal);
            return deleted ? Results.Ok() : Results.BadRequest("Solo puedes eliminar solicitudes pendientes");
        })
        .WithName("DeletePendingLeaveRequest");

        #region approve/reject

        // Aprobar solicitud
        group.MapPatch("/{uuid:guid}/approve", async (Guid uuid, ClaimsPrincipal principal, LeaveRequestUseCase app) =>
        {
            var success = await app.Approve(uuid, principal);

            return success
                ? Results.Ok()
                : Results.NotFound();
        })
        .WithName("ApproveLeaveRequest");

        // Rechazar solicitud
        group.MapPatch("/{uuid:guid}/reject", async (Guid uuid, string dto, ClaimsPrincipal principal, LeaveRequestUseCase app) =>
        {
            var success = await app.Reject(uuid, dto, principal);

            return success
                ? Results.Ok()
                : Results.NotFound();
        })
        .WithName("RejectLeaveRequest");

        #endregion

        #region Incapacities Documents

        group.MapGet("/{leaveRequestUuid:guid}/attachments", async (Guid leaveRequestUuid, LeaveRequestUseCase app) =>
        {
            var attachments = await app.GetAttachments(leaveRequestUuid);
            return Results.Ok(attachments);
        })
        .WithName("GetLeaveRequestAttachments");

        group.MapGet("/attachments/{attachmentUuid:guid}/download", async (Guid attachmentUuid, LeaveRequestUseCase app) =>
        {
            var attachment = await app.GetAttachmentFile(attachmentUuid);

            if (attachment is null)
                return Results.NotFound();

            var fileBytes = Convert.FromBase64String(attachment.ContentBase64);

            return Results.File(
                fileBytes,
                attachment.ContentType,
                attachment.FileName
            );
        })
        .WithName("DownloadLeaveAttachment");

        #endregion
    }
}
