using Aplicacion.UseCases;
using Dominio.Entidades;


namespace ApiBackend.Endpoints;

public static class AttendanceEndpoints
{
    public static void MapAttendanceEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/attendance")
            .WithTags(nameof(Attendance));

        group.MapPost("/check-in", async (Guid employeeUuid,AttendanceUseCase app) =>
        {
            var success = await app.CheckIn(employeeUuid);

            return success
                ? Results.Ok()
                : Results.BadRequest("No se pudo realizar el check-in");
        })
        .WithName("AttendanceCheckIn");

        group.MapPost("/check-out", async (Guid employeeUuid,AttendanceUseCase app) =>
        {
            var success = await app.CheckOut(employeeUuid);

            return success
                ? Results.Ok()
                : Results.BadRequest("No se pudo realizar el check-out");
        })
        .WithName("AttendanceCheckOut");

        group.MapGet("/employee/{employeeUuid:guid}", async (Guid employeeUuid,AttendanceUseCase app) =>
        {
            var data = await app.GetByEmployee(employeeUuid);
            return Results.Ok(data);
        })
        .WithName("GetAttendanceByEmployee");

        group.MapGet("/range", async (DateOnly from,DateOnly to, AttendanceUseCase app) =>
        {
            var data = await app.GetByRange(from, to);
            return Results.Ok(data);
        })
        .WithName("GetAttendanceByRange");
    }
}
