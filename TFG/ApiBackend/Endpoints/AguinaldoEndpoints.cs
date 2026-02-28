using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints;

public static class BonusEndpoints
{
    public static void MapBonusEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/Bonus").WithTags("Bonus");

        // POST /api/Bonus/calculate
        group.MapPost("/calculate", async Task<Results<Ok<List<BonusRecordResponse>>, BadRequest<string>>> (
            CalculateBonusRequest req,
            TFGContext db) =>
        {
            try
            {
                var uc = new BonusUseCase(db);
                var result = await uc.CalculateAsync(req);
                return TypedResults.Ok(result);
            }
            catch (Exception ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }
        })
        .WithName("CalculateBonus");

        // GET /api/Bonus?companyUuid=...&year=2025
        group.MapGet("/", async Task<Results<Ok<List<BonusRecordResponse>>, BadRequest<string>>> (
            Guid companyUuid,
            int year,
            TFGContext db) =>
        {
            try
            {
                var uc = new BonusUseCase(db);
                var result = await uc.ListAsync(companyUuid, year);
                return TypedResults.Ok(result);
            }
            catch (Exception ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }
        })
        .WithName("ListBonusRecords");

        group.MapGet("/mine", async Task<Results<Ok<List<BonusRecordResponse>>, BadRequest<string>>> (
            int year,
            ClaimsPrincipal principal,
            TFGContext db) =>
        {
            try
            {
                var employeeUuid = principal.GetEmployeeUuid();
                var companyUuid = await db.Employees
                    .Where(e => e.Uuid == employeeUuid)
                    .Select(e => e.CompanyUuid)
                    .FirstOrDefaultAsync();

                if (companyUuid == Guid.Empty)
                {
                    return TypedResults.BadRequest("No se pudo determinar la compañía del usuario autenticado.");
                }

                var uc = new BonusUseCase(db);
                var result = await uc.ListAsync(companyUuid, year);
                return TypedResults.Ok(result);
            }
            catch (Exception ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }
        })
        .WithName("ListMyCompanyBonusRecords");

        // POST /api/Bonus/calculate-mine
        group.MapPost("/calculate-mine", async Task<Results<Ok<List<BonusRecordResponse>>, BadRequest<string>>>(
            CalculateMyBonusRequest req,
            ClaimsPrincipal principal,
            TFGContext db) =>
        {
            try
            {
                var employeeUuid = principal.GetEmployeeUuid();
                var companyUuid = await db.Employees
                    .Where(e => e.Uuid == employeeUuid)
                    .Select(e => e.CompanyUuid)
                    .FirstOrDefaultAsync();

                if (companyUuid == Guid.Empty)
                {
                    return TypedResults.BadRequest("No se pudo determinar la compañía del usuario autenticado.");
                }

                var uc = new BonusUseCase(db);
                var result = await uc.CalculateAsync(new CalculateBonusRequest
                {
                    CompanyUuid = companyUuid,
                    Year = req.Year,
                    OnlyActiveEmployees = req.OnlyActiveEmployees
                });

                return TypedResults.Ok(result);
            }
            catch (Exception ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }
        })
        .WithName("CalculateMyCompanyBonusRecords");

        // POST /api/Bonus/{uuid}/pay
        group.MapPost("/{uuid:guid}/pay", async (Guid uuid, TFGContext db) =>
        {
            var uc = new BonusUseCase(db);
            await uc.MarkAsPaidAsync(uuid, DateOnly.FromDateTime(DateTime.UtcNow));
            return Results.Ok();
        })
        .WithName("PayBonusRecord");

    }
}
