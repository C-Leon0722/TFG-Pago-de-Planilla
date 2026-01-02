using Aplicacion.DTOs.Employee.LeaveRequested;
using Aplicacion.UseCases;
using Infrastructura.Extensions;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Security.Claims;

namespace ApiBackend.Endpoints;

public static class LeaveRequestEndpoints
{
    public static void MapLeaveRequestEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes
            .MapGroup("/api/leave-requests")
            .WithTags("LeaveRequests");

        // =========================================================
        // 👤 EMPLOYEE
        // =========================================================

        // Solicitar vacaciones / permiso / incapacidad
        group.MapPost("/", async (CreateLeaveRequestDTO dto, ClaimsPrincipal principal, LeaveRequestUseCase app
        ) =>
        {
            var employeeUuid = principal.GetAccountUuid();

            var success = await app.RequestLeave(employeeUuid, dto);

            return success ? Results.Ok() : Results.BadRequest("No se pudo crear la solicitud");
        })
        .WithName("RequestLeave");

        // Ver mis solicitudes
        group.MapGet("/mine", async ( ClaimsPrincipal principal,LeaveRequestUseCase app ) =>
        {
            var employeeUuid = principal.GetAccountUuid();
            var data = await app.GetEmployeeRequests(employeeUuid);

            return Results.Ok(data);
        })
        .WithName("GetMyLeaveRequests");

        // =========================================================
        // 👔 JEFATURA / RRHH
        // =========================================================

        // Ver solicitudes de la empresa
        group.MapGet("/company", async (ClaimsPrincipal principal, LeaveRequestUseCase app
        ) =>
        {
            var companyUuid = principal.GetAccountUuid();
            var data = await app.GetByCompany(companyUuid);

            return Results.Ok(data);
        })
        .WithName("GetCompanyLeaveRequests");

        // Aprobar solicitud
        group.MapPatch("/{uuid:guid}/approve", async (
            Guid uuid,
            ClaimsPrincipal principal,
            LeaveRequestUseCase app
        ) =>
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
            var success = await app.Reject( uuid, dto,principal);

            return success
                ? Results.Ok()
                : Results.NotFound();
        })
        .WithName("RejectLeaveRequest");
    }
}
