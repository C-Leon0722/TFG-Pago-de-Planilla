using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Infrastructura.Contexto;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ApiBackend.Endpoints;

public static class AguinaldoEndpoints
{
    public static void MapAguinaldoEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/Aguinaldo").WithTags("Aguinaldo");

        // POST /api/Aguinaldo/calculate
        group.MapPost("/calculate", async Task<Results<Ok<List<AguinaldoRecordResponse>>, BadRequest<string>>> (
            CalculateAguinaldoRequest req,
            TFGContext db) =>
        {
            try
            {
                var uc = new AguinaldoUseCase(db);
                var result = await uc.CalculateAsync(req);
                return TypedResults.Ok(result);
            }
            catch (Exception ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }
        })
        .WithName("CalculateAguinaldo");

        // GET /api/Aguinaldo?companyUuid=...&year=2025
        group.MapGet("/", async Task<Results<Ok<List<AguinaldoRecordResponse>>, BadRequest<string>>> (
            Guid companyUuid,
            int year,
            TFGContext db) =>
        {
            try
            {
                var uc = new AguinaldoUseCase(db);
                var result = await uc.ListAsync(companyUuid, year);
                return TypedResults.Ok(result);
            }
            catch (Exception ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }
        })
        .WithName("ListAguinaldoRecords");

        // POST /api/Aguinaldo/{uuid}/pay
        group.MapPost("/{uuid:guid}/pay", async (Guid uuid, TFGContext db) =>
        {
            var uc = new AguinaldoUseCase(db);
            await uc.MarkAsPaidAsync(uuid, DateOnly.FromDateTime(DateTime.UtcNow));
            return Results.Ok();
        })
        .WithName("PayAguinaldoRecord");

    }
}
