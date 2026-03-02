using Aplicacion.Pruebas;

namespace ApiBackend.Endpoints;

public static class DevSeedEndpoints
{
    public static void MapDevSeedEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/dev-seed")
            .WithTags("DevSeed");

        group.MapPost("/system", async (SystemSeedUseCase systemSeed) =>
        {
            await systemSeed.SeedAll();
            return Results.Ok("System seed ejecutado correctamente.");
        })
        .WithName("DevSeed_System");

        group.MapPost("/demo", async (DemoDataSeedUseCase demoSeed) =>
        {
            await demoSeed.SeedDemo();
            return Results.Ok("Demo seed ejecutado correctamente.");
        })
        .WithName("DevSeed_Demo");

        group.MapDelete("/reset-demo", async (DemoDataSeedUseCase demoSeed) =>
        {
            await demoSeed.ResetDemoDataKeepingSystemSeedAsync();
            return Results.Ok("Datos de demo eliminados. Se dejó solo system seed.");
        })
        .WithName("DevSeed_ResetDemo");
    }
}
