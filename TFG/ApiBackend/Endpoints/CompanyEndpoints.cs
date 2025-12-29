using Aplicacion.DTOs.Companies;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace ApiBackend.Endpoints;


public static class CompanyEndpoints
{
    public static void MapCompanyEndpoints (this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/company")
            .WithTags(nameof(Company));

        group.MapGet("/", async (CompanyUseCase app) =>
        {
            return await app.GetAllCompanies();
        })
        .WithName("GetAllCompanies");

        group.MapGet("/{uuid}", async Task<Results<Ok<Company>, NotFound>> (Guid uuid, CompanyUseCase app) =>
        {
            return await app.GetCompanyByUuid(uuid) is Company model ? TypedResults.Ok(model) : TypedResults.NotFound();
        })
        .WithName("GetCompanyByUuid");

        group.MapPut("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, UpsertCompanyDTO company, CompanyUseCase app) =>
        {
            var success = await app.UpdateCompany(uuid, company);
            return success ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateCompany");

        group.MapPost("/", async (UpsertCompanyDTO company, CompanyUseCase app) =>
        {
            var newCompany = await app.CreateCompany(company);

            return TypedResults.Created($"/api/Company/{newCompany.Uuid}", newCompany);
        })
        .WithName("CreateCompany");

        group.MapDelete("/{uuid}", async Task<Results<Ok, NotFound>> (Guid uuid, ClaimsPrincipal principal, CompanyUseCase app) =>
        {
            return await app.DeleteCompany(uuid, principal) ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteCompany");
    }
}