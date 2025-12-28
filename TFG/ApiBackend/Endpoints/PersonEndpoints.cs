using Microsoft.EntityFrameworkCore;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
using Aplicacion.DTOs.User;
using System.Security.Claims;
using Infrastructura.Extensions;
namespace ApiBackend.Endpoints;

public static class PersonEndpoints
{
    public static void MapPersonEndpoints (this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/person").WithTags(nameof(Person));

        group.MapGet("/", async (TFGContext db) =>
        {
            return await db.People.ToListAsync();
        })
        .WithName("GetAllPeople");

        group.MapGet("/{uuid}", async Task<Results<Ok<Person>, NotFound>> (Guid uuid, TFGContext db) =>
        {
            return await db.People.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid)
                is Person model
                    ? TypedResults.Ok(model)
                    : TypedResults.NotFound();
        })
        .WithName("GetPersonByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpsertPersonDTO person, TFGContext db) =>
        {
            var affected = await db.People
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Uuid, person.Uuid)
                    .SetProperty(m => m.NationalId, person.NationalId)
                    .SetProperty(m => m.FirstName, person.FirstName)
                    .SetProperty(m => m.LastName, person.LastName)
                    .SetProperty(m => m.Email, person.Email)
                    .SetProperty(m => m.Phone, person.Phone)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdatePerson");

        group.MapPost("/", async (UpsertPersonDTO person, TFGContext db) =>
        {
            var newPerson = new Person
            {
                Uuid = person.Uuid,
                NationalId = person.NationalId,
                FirstName = person.FirstName,
                LastName = person.LastName,
                Email = person.Email,
                Phone = person.Phone,
                CreatedAt = DateTime.UtcNow
            };
            db.People.Add(newPerson);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/Person/{newPerson.Uuid}",person);
        })
        .WithName("CreatePerson");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, ClaimsPrincipal principal, TFGContext db) =>
        {
            var affected = await db.People
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.DeletedAt, DateTime.UtcNow)
                    .SetProperty(m => m.DeletedBy, principal.GetPersonId().ToString())
                    );
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeletePerson");
    }
}
