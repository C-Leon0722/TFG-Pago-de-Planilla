using Aplicacion.Services;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace Aplicacion.UseCases
{
    public class OvertimeUseCase
    {
        private readonly TFGContext _db;
        private readonly IPayrollRuntimeSettingsService _runtimeSettingsService;

        public OvertimeUseCase(TFGContext db, IPayrollRuntimeSettingsService runtimeSettingsService)
        {
            _db = db;
            _runtimeSettingsService = runtimeSettingsService;
        }

        public async Task<bool> RequestOvertime(Guid employeeUuid, DateOnly workDate, decimal hoursRequested, string rateType)
        {
            // Validar rango de horas
            if (hoursRequested <= 0 || hoursRequested > 4)
                throw new ArgumentException(UserFriendlyErrorMessages.InvalidOvertimeHours);

            if (!IsValidRateType(rateType))
                throw new ArgumentException(UserFriendlyErrorMessages.InvalidRateType);

            var today = DateOnly.FromDateTime(DateTime.Today);
            
            // Permitir solicitudes desde hace 7 días hasta hoy
            var oneWeekAgo = today.AddDays(-7);
            if (workDate < oneWeekAgo || workDate > today)
                throw new ArgumentException(UserFriendlyErrorMessages.OvertimeDateInvalid);

            // Validar que el empleado sea válido y activo
            var employee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.Uuid == employeeUuid &&
                    e.Status == EntitiesStatus.Active &&
                    e.DeletedAt == null);

            if (employee is null)
                throw new ArgumentException(UserFriendlyErrorMessages.EmployeeNotFound);

            // Validar que el día haya asistencia (trabajó ese día con check-in y check-out)
            var attendance = await _db.Attendances
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.EmployeeUuid == employeeUuid &&
                    a.WorkDate == workDate &&
                    a.DeletedAt == null);

            if (attendance is null)
                throw new ArgumentException(UserFriendlyErrorMessages.NoAttendanceForOvertimeDay);

            // Validar que haya registro completo (check-in y check-out)
            if (attendance.CheckIn is null || attendance.CheckOut is null)
                throw new ArgumentException("No tiene check-out registrado para ese día. No puedes solicitar horas extra sin completar la asistencia.");

            // Validar que haya trabajado (horas trabajadas registradas)
            if (!attendance.HoursWorked.HasValue || attendance.HoursWorked <= 0)
                throw new ArgumentException("No hay horas de trabajo registradas para ese día.");

            // Validar tope diario total (ordinaria + extra)
            var settings = await _runtimeSettingsService.GetAsync();
            var maxTotalPerDay = settings.WorktimeRules.Overtime.MaxTotalHoursPerDayIncludingOvertime;
            var projectedTotal = (attendance.HoursWorked ?? 0m) + hoursRequested;

            if (projectedTotal > maxTotalPerDay)
                throw new ArgumentException($"Las horas totales del día no pueden superar {maxTotalPerDay} horas.");

            // Validar que no exista una solicitud pendiente o aprobada para ese día
            var hasRequestSameDay = await _db.OvertimeRequests
                .AnyAsync(o =>
                    o.EmployeeUuid == employeeUuid &&
                    o.RequestDate == workDate &&
                    o.DeletedAt == null &&
                    (o.Status == EntitiesStatus.Pending || o.Status == EntitiesStatus.Approved));

            if (hasRequestSameDay)
                throw new ArgumentException(UserFriendlyErrorMessages.OvertimeAlreadyRequested);

            var request = new OvertimeRequest
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = employeeUuid,
                RequestDate = workDate,
                HoursRequested = hoursRequested,
                Status = EntitiesStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _db.OvertimeRequests.Add(request);
            await _db.SaveChangesAsync();

            return true;
        }

        #region Getters

        public async Task<List<OvertimeRequest>> GetMine(Guid employeeUuid)
        {
            return await _db.OvertimeRequests
                .AsNoTracking()
                .Where(o =>
                    o.EmployeeUuid == employeeUuid &&
                    o.DeletedAt == null)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<OvertimeRequest>> GetByCompany(Guid companyUuid)
        {
            return await _db.OvertimeRequests
                .AsNoTracking()
                .Include(o => o.EmployeeUu)
                .Where(o =>
                    o.EmployeeUu.CompanyUuid == companyUuid &&
                    o.DeletedAt == null)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        #endregion

        #region  Approval / Rejection

        public async Task<bool> Approve(Guid overtimeRequestUuid, decimal hoursApproved)
        {
            if (hoursApproved <= 0 || hoursApproved > 4)
                return false;

            var request = await _db.OvertimeRequests
                .FirstOrDefaultAsync(o =>
                    o.Uuid == overtimeRequestUuid &&
                    o.Status == EntitiesStatus.Pending &&
                    o.DeletedAt == null);

            if (request is null)
                return false;

            var attendance = await _db.Attendances
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.EmployeeUuid == request.EmployeeUuid &&
                    a.WorkDate == request.RequestDate &&
                    a.DeletedAt == null);

            if (attendance is null || !attendance.HoursWorked.HasValue)
                return false;

            var settings = await _runtimeSettingsService.GetAsync();
            var maxTotalPerDay = settings.WorktimeRules.Overtime.MaxTotalHoursPerDayIncludingOvertime;
            var projectedTotal = attendance.HoursWorked.Value + hoursApproved;

            if (projectedTotal > maxTotalPerDay)
                return false;

            request.Status = EntitiesStatus.Approved;
            request.UpdatedAt = DateTime.UtcNow;

            var entry = new OvertimeEntry
            {
                Uuid = Guid.CreateVersion7(),
                OvertimeRequestUuid = request.Uuid,
                WorkDate = request.RequestDate,
                HoursApproved = hoursApproved,
                RateType = OvertimeRateType.Extra15
            };

            _db.OvertimeEntries.Add(entry);
            await _db.SaveChangesAsync();

            return true;
        }

        public async Task<bool> Reject(Guid overtimeRequestUuid)
        {
            var request = await _db.OvertimeRequests
                .FirstOrDefaultAsync(o =>
                    o.Uuid == overtimeRequestUuid &&
                    o.Status == EntitiesStatus.Pending &&
                    o.DeletedAt == null);

            if (request is null)
                return false;

            request.Status = EntitiesStatus.Rejected;
            request.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CancelPending(Guid overtimeRequestUuid, Guid employeeUuid)
        {
            var request = await _db.OvertimeRequests
                .FirstOrDefaultAsync(o =>
                    o.Uuid == overtimeRequestUuid &&
                    o.EmployeeUuid == employeeUuid &&
                    o.Status == EntitiesStatus.Pending &&
                    o.DeletedAt == null);

            if (request is null)
                return false;

            request.DeletedAt = DateTime.UtcNow;
            request.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return true;
        }

        #endregion

        #region Validaciones

        private static bool IsValidRateType(string rateType)
        {
            return rateType == OvertimeRateType.Extra15 ||
                   rateType == OvertimeRateType.Double ||
                   rateType == OvertimeRateType.Triple;
        }

        private async Task<EmploymentContract?> GetActiveContractForDate(Guid employeeUuid, DateOnly workDate)
        {
            return await _db.EmploymentContracts
                .AsNoTracking()
                .Include(c => c.WorkScheduleUu)
                .Where(c =>
                    c.EmployeeUuid == employeeUuid &&
                    c.DeletedAt == null &&
                    c.StartDate <= workDate &&
                    (c.EndDate == null || c.EndDate >= workDate))
                .OrderByDescending(c => c.StartDate)
                .FirstOrDefaultAsync();
        }

        private static decimal GetScheduleDailyHours(TimeOnly dayStart, TimeOnly dayEnd)
        {
            var start = dayStart.ToTimeSpan();
            var end = dayEnd.ToTimeSpan();

            var duration = end - start;
            if (duration < TimeSpan.Zero)
                duration += TimeSpan.FromHours(24);

            return (decimal)duration.TotalHours;
        }

        private static bool ValidateOrdinaryLimits(WorkSchedule schedule, Aplicacion.Options.PayrollCROptions settings)
        {
            var dailyHours = GetScheduleDailyHours(schedule.DayStart, schedule.DayEnd);
            var weeklyHours = schedule.WeeklyHours;
            var limits = settings.WorktimeRules.OrdinaryWorkdayLimits;

            var isNight = schedule.Name.Contains("Nocturna", StringComparison.OrdinalIgnoreCase);
            var isMixed = schedule.Name.Contains("Mixta", StringComparison.OrdinalIgnoreCase);

            if (isNight)
                return dailyHours <= limits.NightHoursPerDayMax && weeklyHours <= limits.NightHoursPerWeekMax;

            if (isMixed)
                return dailyHours <= limits.MixedHoursPerDayMax && weeklyHours <= limits.MixedHoursPerWeekMax;

            return dailyHours <= limits.DayHoursPerDayMax && weeklyHours <= limits.DayHoursPerWeekMax;
        }

        #endregion
    }
}
