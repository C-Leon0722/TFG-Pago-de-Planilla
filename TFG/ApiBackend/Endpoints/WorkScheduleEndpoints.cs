using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class WorkScheduleEndpoints
    {
        public static void MapWorkScheduleEndpoints(
            this IEndpointRouteBuilder routes)
        {
            var group = routes
                .MapGroup("/api/work-schedules")
                .WithTags(nameof(WorkSchedule));

            group.MapGet("/", async (WorkScheduleUseCase app, Infrastructura.Contexto.TFGContext db) =>
            {
                var schedules = await app.GetAll();
                var result = schedules.Select(s => new WorkScheduleDetailDTO
                {
                    Uuid = s.Uuid,
                    Name = s.Name,
                    WeeklyHours = s.WeeklyHours,
                    DayStart = s.DayStart,
                    DayEnd = s.DayEnd,
                    DailyHours = CalculateDailyHours(s.DayStart, s.DayEnd),
                    DaysOfWeek = s.DaysOfWeek,
                    Notes = s.Notes,
                    RelatedContractsCount = db.EmploymentContracts.Count(ec => ec.WorkScheduleUuid == s.Uuid && ec.DeletedAt == null)
                }).ToList();
                return Results.Ok(result);
            });

            group.MapGet("/{uuid:guid}", async (Guid uuid, WorkScheduleUseCase app, Infrastructura.Contexto.TFGContext db) =>
            {
                var result = await app.GetByUuid(uuid);
                if (result == null) return Results.NotFound();
                
                var dto = new WorkScheduleDetailDTO
                {
                    Uuid = result.Uuid,
                    Name = result.Name,
                    WeeklyHours = result.WeeklyHours,
                    DayStart = result.DayStart,
                    DayEnd = result.DayEnd,
                    DailyHours = CalculateDailyHours(result.DayStart, result.DayEnd),
                    DaysOfWeek = result.DaysOfWeek,
                    Notes = result.Notes,
                    RelatedContractsCount = db.EmploymentContracts.Count(ec => ec.WorkScheduleUuid == result.Uuid && ec.DeletedAt == null)
                };
                return Results.Ok(dto);
            });

            group.MapPost("/", async (UpsertWorkScheduleDTO dto, WorkScheduleUseCase app) =>
            {
                try
                {
                    var result = await app.Create(dto);
                    return Results.Created($"/api/work-schedules/{result.Uuid}", result);
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(ex.Message);
                }
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, UpsertWorkScheduleDTO dto, WorkScheduleUseCase app) =>
            {
                try
                {
                    var success = await app.Update(uuid, dto);
                    return success ? Results.Ok() : Results.NotFound();
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(ex.Message);
                }
            });

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, WorkScheduleUseCase app, Infrastructura.Contexto.TFGContext db) =>
            {
                try
                {
                    // Validar que no esté relacionado a ningún EmploymentContract
                    var relatedContractsCount = db.EmploymentContracts.Count(ec => ec.WorkScheduleUuid == uuid && ec.DeletedAt == null);
                    if (relatedContractsCount > 0)
                    {
                        return Results.BadRequest(new 
                        { 
                            success = false, 
                            message = $"No se puede eliminar este horario porque está siendo usado por {relatedContractsCount} contrato(s). Cambia el horario en los contratos antes de eliminar este horario." 
                        });
                    }

                    var success = await app.Delete(uuid, principal);
                    return success 
                        ? Results.Ok(new { success = true, message = "Horario eliminado correctamente" }) 
                        : Results.BadRequest(new { success = false, message = "No se pudo eliminar el horario" });
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(new { success = false, message = ex.Message });
                }
            });
        }

        private static decimal CalculateDailyHours(TimeOnly dayStart, TimeOnly dayEnd)
        {
            var startTicks = dayStart.Ticks;
            var endTicks = dayEnd.Ticks;
            var durationTicks = endTicks - startTicks;
            var hours = durationTicks / (decimal)TimeSpan.TicksPerHour;
            return hours;
        }
    }
}
