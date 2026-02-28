using Aplicacion.DTOs.Companies;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace ApiBackend.Endpoints;

public static class LeaveTypeEndpoints
{
    public static void MapLeaveTypeEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/LeaveType")
            .WithTags(nameof(LeaveType));

        group.MapGet("/", async (LeaveTypeUseCase leaveTypeUseCase) =>
        {
            return await leaveTypeUseCase.GetAllLeaveTypes();
        })
        .WithName("GetAllLeaveTypes");

        group.MapGet("/{uuid}", async Task<Results<Ok<LeaveType>, NotFound>> (Guid uuid, LeaveTypeUseCase leaveTypeUseCase) =>
        {
            return await leaveTypeUseCase.GetLeaveTypeByUuid(uuid) is LeaveType model ? TypedResults.Ok(model) : TypedResults.NotFound();
        })
        .WithName("GetLeaveTypeByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpsertLeaveTypeDTO account, LeaveTypeUseCase leaveTypeUseCase) =>
        {
            var success = await leaveTypeUseCase.UpdateLeaveType(uuid, account);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateLeaveType");

        group.MapPost("/", async (UpsertLeaveTypeDTO account, LeaveTypeUseCase leaveTypeUseCase) =>
        {
            var newLeaveType = await leaveTypeUseCase.CreateLeaveType(account);

            return TypedResults.Created($"/api/LeaveType/{newLeaveType.Uuid}", newLeaveType);
        })
        .WithName("CreateLeaveType");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound, BadRequest>> (Guid uuid, ClaimsPrincipal principal, LeaveTypeUseCase leaveTypeUseCase) =>
        {
            if (principal == null)
                return TypedResults.BadRequest();

            var success = await leaveTypeUseCase.DeleteLeaveType(uuid, principal);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteLeaveType");
    }
}
