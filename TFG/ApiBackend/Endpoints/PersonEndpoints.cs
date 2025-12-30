using Aplicacion.DTOs.User;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace ApiBackend.Endpoints;

public static class PersonEndpoints
{
    public static void MapPersonEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/Person").WithTags(nameof(Person));

        group.MapGet("/", async (PersonUseCase app) =>
        {
            return await app.GetAllPeople();
        })
        .WithName("GetAllPersons");

        group.MapGet("/{uuid}", async Task<Results<Ok<Person>, NotFound>> (Guid uuid, PersonUseCase app) =>
        {
            return await app.GetPersonByUuid(uuid) is Person model ? TypedResults.Ok(model) : TypedResults.NotFound();
        })
        .WithName("GetPersonByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpsertPersonDTO department, PersonUseCase app) =>
        {
            var success = await app.UpdatePerson(uuid, department);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdatePerson");

        group.MapPost("/", async (UpsertPersonDTO department, PersonUseCase app) =>
        {
            var newPerson = await app.CreatePerson(department);

            return TypedResults.Created($"/api/Person/{newPerson.Uuid}", newPerson);
        })
        .WithName("CreatePerson");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound, BadRequest>> (Guid uuid, ClaimsPrincipal principal, PersonUseCase app) =>
        {
            if (principal == null)
                return TypedResults.BadRequest();

            var success = await app.DeletePerson(uuid, principal);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeletePerson");
    }
}
