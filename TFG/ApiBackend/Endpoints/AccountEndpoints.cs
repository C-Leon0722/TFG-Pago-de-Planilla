using Aplicacion.DTOs.User;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace ApiBackend.Endpoints;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/Account").WithTags(nameof(Account));

        group.MapGet("/", async (AccountUseCase app) =>
        {
            return await app.GetAllAccounts();
        })
        .WithName("GetAllAccounts");

        group.MapGet("/{uuid}", async Task<Results<Ok<Account>, NotFound>> (Guid uuid, AccountUseCase app) =>
        {
            return await app.GetAccountByUuid(uuid) is Account model ? TypedResults.Ok(model) : TypedResults.NotFound();
        })
        .WithName("GetAccountByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpdateAccountDTO account, AccountUseCase app) =>
        {
            var success = await app.UpdateAccount(uuid, account);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateAccount");

        group.MapPut("/password/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, string password, AccountUseCase app) =>
        {
            var success = await app.UpdatePassword(uuid, password);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateAccountPasswordOnAccount");

        group.MapPost("/", async (CreateAccountDTO account, AccountUseCase app) =>
        {
            var newAccount = await app.CreateAccount(account);

            return TypedResults.Created($"/api/Account/{newAccount.Uuid}", newAccount);
        })
        .WithName("CreateAccount");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound, BadRequest>> (Guid uuid, ClaimsPrincipal principal, AccountUseCase app) =>
        {
            if (principal == null)
                return TypedResults.BadRequest();

            var success = await app.DeleteAccount(uuid, principal);

            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteAccount");
    }
}
