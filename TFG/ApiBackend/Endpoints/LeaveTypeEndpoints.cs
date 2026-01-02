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

        group.MapGet("/", async (LeaveTypeUseCase app) =>
        {
            return await app.GetAllLeaveTypes();
        })
        .WithName("GetAllLeaveTypes");

        group.MapGet("/{uuid}", async Task<Results<Ok<LeaveType>, NotFound>> (Guid uuid, LeaveTypeUseCase app) =>
        {
            return await app.GetLeaveTypeByUuid(uuid) is LeaveType model ? TypedResults.Ok(model) : TypedResults.NotFound();
        })
        .WithName("GetLeaveTypeByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpsertLeaveTypeDTO account, LeaveTypeUseCase app) =>
        {
            var success = await app.UpdateLeaveType(uuid, account);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateLeaveType");

        group.MapPost("/", async (UpsertLeaveTypeDTO account, LeaveTypeUseCase app) =>
        {
            var newLeaveType = await app.CreateLeaveType(account);

            return TypedResults.Created($"/api/LeaveType/{newLeaveType.Uuid}", newLeaveType);
        })
        .WithName("CreateLeaveType");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound, BadRequest>> (Guid uuid, ClaimsPrincipal principal, LeaveTypeUseCase app) =>
        {
            if (principal == null)
                return TypedResults.BadRequest();

            var success = await app.DeleteLeaveType(uuid, principal);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteLeaveType");
    }
}
