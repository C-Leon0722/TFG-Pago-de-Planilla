using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Infrastructura.Contexto;
using Microsoft.AspNetCore.Http.HttpResults;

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
