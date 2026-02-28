using Aplicacion.UseCases;
using Dominio.Entidades;
using Infrastructura.Extensions;
using System.Security.Claims;


namespace ApiBackend.Endpoints;

public static class AttendanceEndpoints
{
    public static void MapAttendanceEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/attendance")
            .WithTags(nameof(Attendance))
            .RequireAuthorization();

        group.MapPost("/check-in", async (ClaimsPrincipal principal, AttendanceUseCase app) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();
            var success = await app.CheckIn(employeeUuid);

            return success
                ? Results.Ok()
                : Results.BadRequest("No se pudo realizar el check-in");
        })
        .WithName("AttendanceCheckIn");

        group.MapPost("/check-out", async (ClaimsPrincipal principal, AttendanceUseCase app) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();
            var success = await app.CheckOut(employeeUuid);

            return success
                ? Results.Ok()
                : Results.BadRequest("No se pudo realizar el check-out");
        })
        .WithName("AttendanceCheckOut");

        group.MapPost("/team/{employeeUuid:guid}/check-in", async (Guid employeeUuid, ClaimsPrincipal principal, AttendanceUseCase app) =>
        {
            var directorEmployeeUuid = principal.GetEmployeeUuid();
            var success = await app.DirectorCheckIn(directorEmployeeUuid, employeeUuid);

            return success
                ? Results.Ok()
                : Results.BadRequest("No se pudo marcar la entrada del colaborador");
        })
        .WithName("AttendanceTeamCheckIn");

        group.MapPost("/team/{employeeUuid:guid}/check-out", async (Guid employeeUuid, ClaimsPrincipal principal, AttendanceUseCase app) =>
        {
            var directorEmployeeUuid = principal.GetEmployeeUuid();
            var success = await app.DirectorCheckOut(directorEmployeeUuid, employeeUuid);

            return success
                ? Results.Ok()
                : Results.BadRequest("No se pudo marcar la salida del colaborador");
        })
        .WithName("AttendanceTeamCheckOut");

        group.MapGet("/team/today", async (ClaimsPrincipal principal, AttendanceUseCase app) =>
        {
            var directorEmployeeUuid = principal.GetEmployeeUuid();
            var data = await app.GetDirectorTeamToday(directorEmployeeUuid);
            return Results.Ok(data);
        })
        .WithName("GetAttendanceTeamToday");

        group.MapGet("/mine", async (ClaimsPrincipal principal, AttendanceUseCase app) =>
        {
            var employeeUuid = principal.GetEmployeeUuid();
            var data = await app.GetByEmployee(employeeUuid);
            return Results.Ok(data);
        })
        .WithName("GetMyAttendance");

        group.MapGet("/employee/{employeeUuid:guid}", async (Guid employeeUuid, AttendanceUseCase app) =>
        {
            var data = await app.GetByEmployee(employeeUuid);
            return Results.Ok(data);
        })
        .WithName("GetAttendanceByEmployee");

        group.MapGet("/range", async (DateOnly from, DateOnly to, AttendanceUseCase app) =>
        {
            var data = await app.GetByRange(from, to);
            return Results.Ok(data);
        })
        .WithName("GetAttendanceByRange");
    }
}
