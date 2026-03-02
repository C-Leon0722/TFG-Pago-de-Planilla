using Aplicacion.Options;
using Aplicacion.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Security.Claims;

namespace ApiBackend.Endpoints;

public static class PayrollRuntimeSettingsEndpoints
{
    public static void MapPayrollRuntimeSettingsEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/settings/payroll-runtime")
            .WithTags("PayrollRuntimeSettings")
            .RequireAuthorization();

        group.MapGet("/", async Task<Results<Ok<PayrollCROptions>, ForbidHttpResult>>(ClaimsPrincipal principal, IPayrollRuntimeSettingsService service) =>
        {
            if (!principal.IsInRole("Admin"))
                return TypedResults.Forbid();

            var settings = await service.GetAsync();
            return TypedResults.Ok(settings);
        })
        .WithName("GetPayrollRuntimeSettings");

        group.MapPut("/", async Task<Results<Ok<PayrollCROptions>, BadRequest<string>, ForbidHttpResult>>(ClaimsPrincipal principal, PayrollCROptions request, IPayrollRuntimeSettingsService service) =>
        {
            if (!principal.IsInRole("Admin"))
                return TypedResults.Forbid();

            try
            {
                var updated = await service.UpdateAsync(request);
                return TypedResults.Ok(updated);
            }
            catch (ArgumentException ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }
        })
        .WithName("UpdatePayrollRuntimeSettings");
    }
}
