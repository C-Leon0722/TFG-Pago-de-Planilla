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
            var result = await demoSeed.SeedDemo();
            return Results.Ok(result);
        })
        .WithName("DevSeed_Demo");

        group.MapDelete("/reset-demo", async (DemoDataSeedUseCase demoSeed) =>
        {
            await demoSeed.ResetDemoDataKeepingSystemSeedAsync();
            return Results.Ok("Datos de demo eliminados. Se conservó system seed.");
        })
        .WithName("DevSeed_ResetDemo");

        group.MapDelete("/hard-reset-demo", async (DemoDataSeedUseCase demoSeed) =>
        {
            await demoSeed.HardDeleteDemoDataKeepingSystemSeedAsync();
            return Results.Ok("Hard delete de datos demo completado. System seed conservado.");
        })
        .WithName("DevSeed_HardResetDemo");

        group.MapDelete("/nuke", async (DemoDataSeedUseCase demoSeed) =>
        {
            await demoSeed.NukeDatabaseHardDeleteEverything();
            return Results.Ok("Base de datos completamente limpia. Todo eliminado (incluyendo system seed).");
        })
        .WithName("DevSeed_Nuke");
    }
}
