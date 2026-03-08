using Aplicacion.DTOs.Validation;
using Aplicacion.Options;
using Aplicacion.Services;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Aplicacion.UseCases;

public class ValidationUseCase
{
    private readonly TFGContext _db;
    private readonly IPayrollRuntimeSettingsService _runtimeSettingsService;
    private PayrollCROptions _options;

    public ValidationUseCase(TFGContext db, IOptions<PayrollCROptions> options, IPayrollRuntimeSettingsService runtimeSettingsService)
    {
        _db = db;
        _runtimeSettingsService = runtimeSettingsService;
        _options = options.Value;
    }

    public async Task<ValidatePayrollExecutionResponseDTO> ValidatePayrollExecutionAsync(Guid periodUuid)
    {
        _options = await _runtimeSettingsService.GetAsync();

        var response = new ValidatePayrollExecutionResponseDTO { IsValid = true };

        var period = await _db.PayrollPeriods
            .Include(p => p.CalendarUu)
            .FirstOrDefaultAsync(p => p.Uuid == periodUuid);

        if (period is null)
        {
            response.IsValid = false;
            response.Errors.Add("Período de nómina no encontrado.");
            return response;
        }

        var cutoffDate = period.EndDate
            .ToDateTime(TimeOnly.MinValue)
            .AddHours(_options.Cutoffs.PayrollExecutionGraceHoursAfterPeriodEnd);

        if (DateTime.UtcNow > cutoffDate)
        {
            response.IsValid = false;
            response.Errors.Add($"Ha pasado el cutoff. Plazo máximo: {cutoffDate:dd/MM/yyyy HH:mm}");
        }

        if (period.Status == "CLOSED")
        {
            response.IsValid = false;
            response.Errors.Add("El período está cerrado y no puede ser ejecutado nuevamente.");
        }

        var companyUuid = period.CalendarUu.CompanyUuid;
        var employeesWithoutContract = await _db.Employees
            .Where(e => e.CompanyUuid == companyUuid && e.Status == EntitiesStatus.Active && e.DeletedAt == null)
            .Where(e => !e.EmploymentContracts.Any(c => c.Status == EntitiesStatus.Active))
            .Select(e => $"{e.PersonUu.FirstName} {e.PersonUu.LastName}")
            .ToListAsync();

        if (employeesWithoutContract.Any())
        {
            response.Warnings.Add($"Empleados sin contrato activo: {string.Join(", ", employeesWithoutContract.Take(3))}");
        }

        return response;
    }

    public async Task<ValidateLeaveRequestResponseDTO> ValidateLeaveRequestAsync(
        ValidateLeaveRequestRequestDTO request)
    {
        _options = await _runtimeSettingsService.GetAsync();

        var response = new ValidateLeaveRequestResponseDTO { IsValid = true };

        if (request.EndDate < request.StartDate)
        {
            response.IsValid = false;
            response.Errors.Add("La fecha final no puede ser menor a la fecha inicial.");
            return response;
        }

        var cutoffDateTime = DateTime.UtcNow.AddHours(_options.Cutoffs.LeaveRequestMinimumHoursInAdvance);
        if (request.StartDate.ToDateTime(TimeOnly.MinValue) < cutoffDateTime)
        {
            response.IsValid = false;
            response.Errors.Add($"Debe solicitarse con mínimo {_options.Cutoffs.LeaveRequestMinimumHoursInAdvance} horas de anticipación.");
        }

        var employee = await _db.Employees
            .Include(e => e.LeaveRequests)
            .FirstOrDefaultAsync(e => e.Uuid == request.EmployeeUuid && e.Status == EntitiesStatus.Active && e.DeletedAt == null);

        if (employee is null)
        {
            response.IsValid = false;
            response.Errors.Add("Empleado no activo o no encontrado.");
            return response;
        }

        var leaveType = await _db.LeaveTypes
            .FirstOrDefaultAsync(lt => lt.Uuid == request.LeaveTypeUuid && lt.DeletedAt == null);

        if (leaveType is null)
        {
            response.IsValid = false;
            response.Errors.Add("Tipo de permiso no válido.");
            return response;
        }

        var currentYear = DateTime.UtcNow.Year;
        var usedDaysThisYear = employee.LeaveRequests
            .Where(lr => lr.CreatedAt.Year == currentYear && lr.Status == "APPROVED" && lr.DeletedAt == null)
            .Sum(lr => (int)((lr.EndDate.Date - lr.StartDate.Date).TotalDays + 1));

        var requestedDays = (request.EndDate.DayNumber - request.StartDate.DayNumber) + 1;
        response.AvailableDays = requestedDays - usedDaysThisYear;

        var overlappingRequests = employee.LeaveRequests
            .Where(lr => lr.LeaveTypeUuid == request.LeaveTypeUuid
                && lr.Status == "APPROVED"
                && lr.DeletedAt == null
                && !(DateOnly.FromDateTime(lr.EndDate) < request.StartDate || DateOnly.FromDateTime(lr.StartDate) > request.EndDate))
            .ToList();

        if (overlappingRequests.Any())
        {
            response.IsValid = false;
            response.Errors.Add("Ya existe un permiso aprobado que se superpone en el rango solicitado.");
        }

        return response;
    }

    public async Task<ValidateAttendanceCheckInResponseDTO> ValidateAttendanceCheckInAsync(
        ValidateAttendanceCheckInRequestDTO request)
    {
        var response = new ValidateAttendanceCheckInResponseDTO { CanCheckIn = true };

        var employee = await _db.Employees
            .FirstOrDefaultAsync(e => e.Uuid == request.EmployeeUuid && e.Status == EntitiesStatus.Active && e.DeletedAt == null);

        if (employee is null)
        {
            response.CanCheckIn = false;
            response.Errors.Add("Empleado no activo o no encontrado.");
            return response;
        }

        var todayDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var existingCheckIn = await _db.Attendances
            .FirstOrDefaultAsync(a => a.EmployeeUuid == request.EmployeeUuid
                && a.WorkDate == todayDate
                && a.CheckOut == null
                && a.DeletedAt == null);

        if (existingCheckIn is not null)
        {
            response.CanCheckIn = false;
            response.Errors.Add("Ya hay un check-in sin check-out registrado para hoy.");
        }

        return response;
    }
}
