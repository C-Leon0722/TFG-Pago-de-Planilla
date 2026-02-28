using Aplicacion.DTOs.Validation;
using Aplicacion.UseCases;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints;

public static class ValidationEndpoints
{
    public static void MapValidationEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/validation")
            .WithTags("Validation")
            .RequireAuthorization();

        // ========== FASE 9.1 - VALIDACIONES DE NÓMINA ==========

        group.MapPost("/payroll-execution", async (
            ValidatePayrollExecutionRequestDTO request,
            ValidationUseCase validationUseCase) =>
        {
            if (request.PeriodUuid == Guid.Empty)
                return Results.BadRequest("Period UUID es requerido.");

            var result = await validationUseCase.ValidatePayrollExecutionAsync(request.PeriodUuid);
            return Results.Ok(result);
        })
        .WithName("ValidatePayrollExecution")
        .WithDescription("Valida si un período de nómina puede ser ejecutado (Fase 9.1)");

        // ========== FASE 9.2 - VALIDACIONES DE SOLICITUDES ==========

        group.MapPost("/leave-request", async (
            ValidateLeaveRequestRequestDTO request,
            ValidationUseCase validationUseCase) =>
        {
            var result = await validationUseCase.ValidateLeaveRequestAsync(request);
            return Results.Ok(result);
        })
        .WithName("ValidateLeaveRequest")
        .WithDescription("Valida si una solicitud de permiso puede ser creada (Fase 9.2)");

        // ========== VALIDACIÓN ADICIONAL - ASISTENCIA CHECK-IN ==========

        group.MapPost("/attendance-check-in", async (
            ValidateAttendanceCheckInRequestDTO request,
            ValidationUseCase validationUseCase) =>
        {
            var result = await validationUseCase.ValidateAttendanceCheckInAsync(request);
            return Results.Ok(result);
        })
        .WithName("ValidateAttendanceCheckIn")
        .WithDescription("Valida si un empleado puede hacer check-in (15 min antes de entrada)");
    }
}
