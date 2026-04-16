using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace ApiBackend.Endpoints;

public static class LocationEndpoints
{
    public static void MapLocationEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/location")
            .WithTags("Location")
            .RequireAuthorization();

        group.MapGet("/provinces", async (TFGContext db) =>
        {
            var data = await db.Provinces
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .Select(p => new { p.Uuid, p.Name })
                .ToListAsync();

            return Results.Ok(data);
        })
        .WithName("GetAllProvinces");

        group.MapGet("/cantons/{provinceUuid:guid}", async (Guid provinceUuid, TFGContext db) =>
        {
            var data = await db.Cantons
                .AsNoTracking()
                .Where(c => c.ProvinceUuid == provinceUuid)
                .OrderBy(c => c.Name)
                .Select(c => new { c.Uuid, c.Name, c.ProvinceUuid })
                .ToListAsync();

            return Results.Ok(data);
        })
        .WithName("GetCantonsByProvince");

        group.MapGet("/districts/{cantonUuid:guid}", async (Guid cantonUuid, TFGContext db) =>
        {
            var data = await db.Districts
                .AsNoTracking()
                .Where(d => d.CantonUuid == cantonUuid)
                .OrderBy(d => d.Name)
                .Select(d => new { d.Uuid, d.Name, d.CantonUuid })
                .ToListAsync();

            return Results.Ok(data);
        })
        .WithName("GetDistrictsByCanton");

        group.MapGet("/district/{districtUuid:guid}", async (Guid districtUuid, TFGContext db) =>
        {
            var district = await db.Districts
                .AsNoTracking()
                .Where(d => d.Uuid == districtUuid)
                .Select(d => new
                {
                    d.Uuid,
                    d.Name,
                    d.CantonUuid,
                    ProvinceUuid = d.Canton!.ProvinceUuid,
                    CantonName = d.Canton!.Name,
                    ProvinceName = d.Canton!.Province!.Name
                })
                .FirstOrDefaultAsync();

            return district is null ? Results.NotFound() : Results.Ok(district);
        })
        .WithName("GetDistrictDetail");
    }
}
