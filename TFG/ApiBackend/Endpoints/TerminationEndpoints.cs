using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;

using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class TerminationEndpoints
    {
        public static void MapTerminationEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/terminations")
                              .WithTags(nameof(Termination));

            // Crear terminación (RRHH)
            group.MapPost("/", async ( CreateTerminationDTO dto, TerminationUseCase app) =>
            {
                var result = await app.TerminateEmployee(dto);
                return Results.Created($"/api/terminations/{result.Uuid}", result);
            });

            // Obtener liquidación por empleado
            group.MapGet("/employee/{employeeUuid:guid}", async ( Guid employeeUuid, TerminationUseCase app) =>
            {
                var result = await app.GetByEmployee(employeeUuid);
                return result is null ? Results.NotFound() : Results.Ok(result);
            });          
        }
    }
}
