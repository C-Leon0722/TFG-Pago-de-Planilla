using Microsoft.EntityFrameworkCore;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
using Aplicacion.DTOs.Companies;
namespace ApiBackend.Endpoints;

public static class CompanyEndpoints
{
    public static void MapCompanyEndpoints (this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/company")
            .WithTags(nameof(Company));

        group.MapGet("/", async (TFGContext db) =>
        {
            return await db.Companies.ToListAsync();
        })
        .WithName("GetAllCompanies");

        group.MapGet("/{uuid}", async Task<Results<Ok<Company>, NotFound>> (Guid uuid, TFGContext db) =>
        {
            return await db.Companies.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid)
                is Company model
                    ? TypedResults.Ok(model)
                    : TypedResults.NotFound();
        })
        .WithName("GetCompanyById");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpsertCompanyDTO company, TFGContext db) =>
        {
            var affected = await db.Companies
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Uuid, company.Uuid)
                    .SetProperty(m => m.Name, company.Name)
                    .SetProperty(m => m.LegalId, company.LegalId)
                    .SetProperty(m => m.CountryCode, company.CountryCode)
                    .SetProperty(m => m.Status, company.Status)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateCompany");

        group.MapPost("/", async (UpsertCompanyDTO company, TFGContext db) =>
        {
            var newCompany = new Company
            {
                Uuid = Guid.CreateVersion7(),
                Name = company.Name,
                LegalId = company.LegalId,
                CountryCode = company.CountryCode,
                Status = company.Status,
                CreatedAt = DateTime.UtcNow,
            };

            db.Companies.Add(newCompany);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/Company/{newCompany.Uuid}",company);
        })
        .WithName("CreateCompany");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, TFGContext db) =>
        {
            var affected = await db.Companies
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync( setters => setters
                    .SetProperty(m => m.DeletedAt, DateTime.UtcNow
                    
                );
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteCompany");
    }
}
