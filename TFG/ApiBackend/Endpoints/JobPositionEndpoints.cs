using Aplicacion.DTOs.Companies;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace ApiBackend.Endpoints;

public static class JobPositionEndpoints
{
    public static void MapJobPositionEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/JobPosition").WithTags(nameof(JobPosition));

        group.MapGet("/", async (JobPositionUseCase app) =>
        {
            return await app.GetAllJobPositions();
        })
        .WithName("GetAllJobPositions");

        group.MapGet("/{uuid}", async Task<Results<Ok<JobPosition>, NotFound>> (Guid uuid, JobPositionUseCase app) =>
        {
            return await app.GetJobPositionByUuid(uuid) is JobPosition model ? TypedResults.Ok(model) : TypedResults.NotFound();
        })
        .WithName("GetJobPositionByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpsertJobPositionDTO department, JobPositionUseCase app) =>
        {
            var success = await app.UpdateJobPosition(uuid, department);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateJobPosition");

        group.MapPost("/", async (UpsertJobPositionDTO department, JobPositionUseCase app) =>
        {
            var newJobPosition = await app.CreateJobPosition(department);

            return TypedResults.Created($"/api/JobPosition/{newJobPosition.Uuid}", newJobPosition);
        })
        .WithName("CreateJobPosition");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound, BadRequest>> (Guid uuid, ClaimsPrincipal principal, JobPositionUseCase app) =>
        {
            if (principal == null)
                return TypedResults.BadRequest();

            var success = await app.DeleteJobPosition(uuid, principal);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteJobPosition");
    }
}
