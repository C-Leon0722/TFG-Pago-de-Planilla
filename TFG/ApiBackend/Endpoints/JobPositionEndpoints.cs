using Aplicacion.DTOs.Companies;
using Aplicacion.Services;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace ApiBackend.Endpoints;

public static class JobPositionEndpoints
{
    public static void MapJobPositionEndpoints (this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/jobPosition").WithTags(nameof(JobPosition));

        group.MapGet("/", async (TFGContext db) =>
        {
            return await db.JobPositions.ToListAsync();
        })
        .WithName("GetAllJobPositions");

        group.MapGet("/{uuid}", async Task<Results<Ok<JobPosition>, NotFound>> (Guid uuid, TFGContext db) =>
        {
            return await db.JobPositions.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid)
                is JobPosition model
                    ? TypedResults.Ok(model)
                    : TypedResults.NotFound();
        })
        .WithName("GetJobPositionByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound, BadRequest<string>>> (Guid uuid, UpsertJobPositionDTO jobPosition, ValidationService validationService, TFGContext db) =>
        {
            if (!validationService.CompanyExists(jobPosition.CompanyUuid))
                return TypedResults.BadRequest("The specified CompanyUuid does not exist.");

            var affected = await db.JobPositions
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.CompanyUuid, jobPosition.CompanyUuid)
                    .SetProperty(m => m.Name, jobPosition.Name)
                    .SetProperty(m => m.Status, jobPosition.Status)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateJobPosition");

        group.MapPost("/", async Task<Results<BadRequest<string>, Created<JobPosition>>>(UpsertJobPositionDTO jobPosition, ValidationService validationService, TFGContext db) =>
        {
            if(!validationService.CompanyExists(jobPosition.CompanyUuid))
                return TypedResults.BadRequest("The specified CompanyUuid does not exist.");

            var newJobPosition = new JobPosition
            {
                Uuid = Guid.CreateVersion7(),
                CompanyUuid = jobPosition.CompanyUuid,
                Name = jobPosition.Name,
                Status = jobPosition.Status,
                CreatedAt = DateTime.UtcNow
            };

            db.JobPositions.Add(newJobPosition);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/JobPosition/{newJobPosition.Uuid}", newJobPosition);
        })
        .WithName("CreateJobPosition");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, ClaimsPrincipal principal, TFGContext db) =>
        {
            var affected = await db.JobPositions
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setter => setter
                    .SetProperty(r => r.DeletedAt, DateTime.UtcNow)
                    .SetProperty(r => r.Status, EntitiesStatus.Deleted)
                    .SetProperty(r => r.DeletedBy, principal.GetPersonId()));

            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteJobPosition");
    }
}
