
using Infrastructura.Contexto;

namespace TrasportistAPI.Endpoints.Health
{
    public static class HealthEndpoints
    {
        public static void MapHealthEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/health")
                .WithTags("Health");

            group.MapGet("/", async (TFGContext db) =>
            {
                bool dbConnectionOk = await db.Database.CanConnectAsync();
                var healthStatus = new
                {
                    ApiStatus = "Running",
                    DatabaseConnection = dbConnectionOk ? "Connected" : "Disconnected",
                    Timestamp = DateTime.UtcNow
                };
                return Results.Ok(healthStatus);
            })
            .WithName("GetHealthStatus")
            .RequireRateLimiting("per-user-73-1m");

            group.MapGet("/ping", () => Results.Ok(new { ApiStatus = "Running", Utc = DateTime.UtcNow }))
            .WithName("Ping");
        }
    }
}
