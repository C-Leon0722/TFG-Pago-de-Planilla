using Microsoft.EntityFrameworkCore;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
namespace ApiBackend.Endpoints;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints (this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/account").WithTags(nameof(Account));

        group.MapGet("/", async (TFGContext db) =>
        {
            return await db.Accounts.ToListAsync();
        })
        .WithName("GetAllAccounts");

        group.MapGet("/{uuid}", async Task<Results<Ok<Account>, NotFound>> (Guid uuid, TFGContext db) =>
        {
            return await db.Accounts.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid)
                is Account model
                    ? TypedResults.Ok(model)
                    : TypedResults.NotFound();
        })
        .WithName("GetAccountByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, Account account, TFGContext db) =>
        {
            var affected = await db.Accounts
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Uuid, account.Uuid)
                    .SetProperty(m => m.CompanyUuid, account.CompanyUuid)
                    .SetProperty(m => m.PersonUuid, account.PersonUuid)
                    .SetProperty(m => m.RoleUuid, account.RoleUuid)
                    .SetProperty(m => m.EmployeeUuid, account.EmployeeUuid)
                    .SetProperty(m => m.Status, account.Status)
                    .SetProperty(m => m.CreatedAt, account.CreatedAt)
                    .SetProperty(m => m.UpdatedAt, account.UpdatedAt)
                    .SetProperty(m => m.DeletedAt, account.DeletedAt)
                    .SetProperty(m => m.DeletedBy, account.DeletedBy)
                    );
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateAccount");

        group.MapPost("/", async (Account account, TFGContext db) =>
        {
            db.Accounts.Add(account);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/Account/{account.Uuid}",account);
        })
        .WithName("CreateAccount");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, TFGContext db) =>
        {
            var affected = await db.Accounts
                .Where(model => model.Uuid == uuid)
                .ExecuteDeleteAsync();
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteAccount");
    }
}
