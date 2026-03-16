using Aplicacion.DTOs.Employee.LeaveRequested;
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
        private static readonly TimeZoneInfo BusinessTimeZone = ResolveBusinessTimeZone();

        public OvertimeUseCase(TFGContext db, IPayrollRuntimeSettingsService runtimeSettingsService)
        {
            _db = db;
            _runtimeSettingsService = runtimeSettingsService;
        }

        public async Task<bool> RequestOvertime(Guid employeeUuid, DateOnly workDate, decimal hoursRequested, string rateType)
        {
            if (!IsValidRequestedOvertimeHours(hoursRequested))
                throw new ArgumentException("Las horas extra deben ser entre 1 y 4, en múltiplos de 0.5 y con un decimal máximo.");

            if (!IsValidRateType(rateType))
                throw new ArgumentException(UserFriendlyErrorMessages.InvalidRateType);

            var today = DateOnly.FromDateTime(DateTime.Today);

            var oneWeekAgo = today.AddDays(-7);
            if (workDate < oneWeekAgo || workDate > today)
                throw new ArgumentException(UserFriendlyErrorMessages.OvertimeDateInvalid);

            var employee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.Uuid == employeeUuid &&
                    e.Status == EntitiesStatus.Active &&
                    e.DeletedAt == null);

            if (employee is null)
                throw new ArgumentException(UserFriendlyErrorMessages.EmployeeNotFound);

            var attendance = await _db.Attendances
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.EmployeeUuid == employeeUuid &&
                    a.WorkDate == workDate &&
                    a.DeletedAt == null);

            if (attendance is null)
                throw new ArgumentException(UserFriendlyErrorMessages.NoAttendanceForOvertimeDay);

            if (attendance.CheckIn is null || attendance.CheckOut is null)
                throw new ArgumentException("No tiene check-out registrado para ese día. No puedes solicitar horas extra sin completar la asistencia.");

            if (!attendance.HoursWorked.HasValue || attendance.HoursWorked <= 0)
                throw new ArgumentException("No hay horas de trabajo registradas para ese día.");

            var activeContract = await GetActiveContractForDate(employeeUuid, workDate);
            if (activeContract?.WorkScheduleUu?.DayEnd is null)
                throw new ArgumentException("No se encontró horario activo para validar horas extra.");

            var actualOvertimeHours = CalculateActualOvertimeHours(workDate, attendance.CheckOut.Value, activeContract.WorkScheduleUu.DayEnd);
            if (actualOvertimeHours < 0.5m)
                throw new ArgumentException("Debe tener al menos 30 minutos de tiempo extra en el día para solicitar horas extra.");

            if (hoursRequested > actualOvertimeHours)
                throw new ArgumentException("Las horas solicitadas no pueden superar las horas extra reales trabajadas en el día.");

            var settings = await _runtimeSettingsService.GetAsync();
            var maxTotalPerDay = settings.WorktimeRules.Overtime.MaxTotalHoursPerDayIncludingOvertime;
            var projectedTotal = (attendance.HoursWorked ?? 0m) + hoursRequested;

            if (projectedTotal > maxTotalPerDay)
                throw new ArgumentException($"Las horas totales del día no pueden superar {maxTotalPerDay} horas.");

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

        public async Task<List<DirectorApprovalItemDTO>> GetPendingForDirector(Guid directorEmployeeUuid)
        {
            var director = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Uuid == directorEmployeeUuid && e.DeletedAt == null);

            if (director is null)
                return [];

            var query = _db.OvertimeRequests
                .AsNoTracking()
                .Include(o => o.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Include(o => o.EmployeeUu)
                    .ThenInclude(e => e.DepartmentUu)
                .Where(o => o.DeletedAt == null)
                .Where(o => o.Status == EntitiesStatus.Pending)
                .Where(o => o.EmployeeUuid != directorEmployeeUuid);

            if (director.DepartmentUuid.HasValue)
            {
                query = query.Where(o => o.EmployeeUu.DepartmentUuid == director.DepartmentUuid);
            }
            else
            {
                query = query.Where(o => o.EmployeeUu.CompanyUuid == director.CompanyUuid);
            }

            return await query
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => new DirectorApprovalItemDTO
                {
                    RequestUuid = o.Uuid,
                    EmployeeUuid = o.EmployeeUuid,
                    EmployeeName = $"{o.EmployeeUu.PersonUu.FirstName} {o.EmployeeUu.PersonUu.LastName}",
                    DepartmentName = o.EmployeeUu.DepartmentUu != null ? o.EmployeeUu.DepartmentUu.Name : "Sin departamento",
                    LeaveTypeName = "Horas extra",
                    Reason = $"Horas extra solicitadas: {o.HoursRequested:N2} h",
                    StartDate = o.RequestDate.ToDateTime(TimeOnly.MinValue),
                    EndDate = o.RequestDate.ToDateTime(TimeOnly.MinValue),
                    TotalDays = Math.Round(o.HoursRequested / 8m, 2),
                    Status = o.Status,
                    CreatedAt = o.CreatedAt,
                    ApprovedAt = o.UpdatedAt
                })
                .ToListAsync();
        }

        public async Task<List<DirectorApprovalItemDTO>> GetHistoryForDirector(Guid directorEmployeeUuid)
        {
            var director = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Uuid == directorEmployeeUuid && e.DeletedAt == null);

            if (director is null)
                return [];

            var query = _db.OvertimeRequests
                .AsNoTracking()
                .Include(o => o.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Include(o => o.EmployeeUu)
                    .ThenInclude(e => e.DepartmentUu)
                .Where(o => o.DeletedAt == null)
                .Where(o => o.Status == EntitiesStatus.Approved || o.Status == EntitiesStatus.Rejected)
                .Where(o => o.EmployeeUuid != directorEmployeeUuid);

            if (director.DepartmentUuid.HasValue)
            {
                query = query.Where(o => o.EmployeeUu.DepartmentUuid == director.DepartmentUuid);
            }
            else
            {
                query = query.Where(o => o.EmployeeUu.CompanyUuid == director.CompanyUuid);
            }

            return await query
                .OrderByDescending(o => o.UpdatedAt ?? o.CreatedAt)
                .Select(o => new DirectorApprovalItemDTO
                {
                    RequestUuid = o.Uuid,
                    EmployeeUuid = o.EmployeeUuid,
                    EmployeeName = $"{o.EmployeeUu.PersonUu.FirstName} {o.EmployeeUu.PersonUu.LastName}",
                    DepartmentName = o.EmployeeUu.DepartmentUu != null ? o.EmployeeUu.DepartmentUu.Name : "Sin departamento",
                    LeaveTypeName = "Horas extra",
                    Reason = $"Horas extra solicitadas: {o.HoursRequested:N2} h",
                    StartDate = o.RequestDate.ToDateTime(TimeOnly.MinValue),
                    EndDate = o.RequestDate.ToDateTime(TimeOnly.MinValue),
                    TotalDays = Math.Round(o.HoursRequested / 8m, 2),
                    Status = o.Status,
                    CreatedAt = o.CreatedAt,
                    ApprovedAt = o.UpdatedAt
                })
                .ToListAsync();
        }

        public async Task<List<DirectorApprovalItemDTO>> GetPendingByCompany(Guid companyUuid)
        {
            return await _db.OvertimeRequests
                .AsNoTracking()
                .Include(o => o.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Include(o => o.EmployeeUu)
                    .ThenInclude(e => e.DepartmentUu)
                .Where(o => o.DeletedAt == null)
                .Where(o => o.Status == EntitiesStatus.Pending)
                .Where(o => o.EmployeeUu.CompanyUuid == companyUuid)
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => new DirectorApprovalItemDTO
                {
                    RequestUuid = o.Uuid,
                    EmployeeUuid = o.EmployeeUuid,
                    EmployeeName = $"{o.EmployeeUu.PersonUu.FirstName} {o.EmployeeUu.PersonUu.LastName}",
                    DepartmentName = o.EmployeeUu.DepartmentUu != null ? o.EmployeeUu.DepartmentUu.Name : "Sin departamento",
                    LeaveTypeName = "Horas extra",
                    Reason = $"Horas extra solicitadas: {o.HoursRequested:N2} h",
                    StartDate = o.RequestDate.ToDateTime(TimeOnly.MinValue),
                    EndDate = o.RequestDate.ToDateTime(TimeOnly.MinValue),
                    TotalDays = Math.Round(o.HoursRequested / 8m, 2),
                    Status = o.Status,
                    CreatedAt = o.CreatedAt,
                    ApprovedAt = o.UpdatedAt
                })
                .ToListAsync();
        }

        public async Task<List<DirectorApprovalItemDTO>> GetHistoryByCompany(Guid companyUuid)
        {
            return await _db.OvertimeRequests
                .AsNoTracking()
                .Include(o => o.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Include(o => o.EmployeeUu)
                    .ThenInclude(e => e.DepartmentUu)
                .Where(o => o.DeletedAt == null)
                .Where(o => o.Status == EntitiesStatus.Approved || o.Status == EntitiesStatus.Rejected)
                .Where(o => o.EmployeeUu.CompanyUuid == companyUuid)
                .OrderByDescending(o => o.UpdatedAt ?? o.CreatedAt)
                .Select(o => new DirectorApprovalItemDTO
                {
                    RequestUuid = o.Uuid,
                    EmployeeUuid = o.EmployeeUuid,
                    EmployeeName = $"{o.EmployeeUu.PersonUu.FirstName} {o.EmployeeUu.PersonUu.LastName}",
                    DepartmentName = o.EmployeeUu.DepartmentUu != null ? o.EmployeeUu.DepartmentUu.Name : "Sin departamento",
                    LeaveTypeName = "Horas extra",
                    Reason = $"Horas extra solicitadas: {o.HoursRequested:N2} h",
                    StartDate = o.RequestDate.ToDateTime(TimeOnly.MinValue),
                    EndDate = o.RequestDate.ToDateTime(TimeOnly.MinValue),
                    TotalDays = Math.Round(o.HoursRequested / 8m, 2),
                    Status = o.Status,
                    CreatedAt = o.CreatedAt,
                    ApprovedAt = o.UpdatedAt
                })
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

        private static bool IsValidRequestedOvertimeHours(decimal hoursRequested)
        {
            if (hoursRequested < 1m || hoursRequested > 4m)
                return false;

            if ((hoursRequested * 10m) % 1m != 0m)
                return false;

            return (hoursRequested * 2m) % 1m == 0m;
        }

        private static decimal CalculateActualOvertimeHours(DateOnly workDate, DateTime checkOutUtc, TimeOnly expectedEnd)
        {
            var checkOutLocal = ToBusinessLocalTime(checkOutUtc);
            var expectedEndDateTime = workDate.ToDateTime(expectedEnd);
            var minutes = (decimal)(checkOutLocal - expectedEndDateTime).TotalMinutes;

            if (minutes < 30m)
                return 0m;

            return Math.Floor((minutes / 30m)) / 2m;
        }

        private static DateTime NormalizeAsUtc(DateTime value)
        {
            if (value.Kind == DateTimeKind.Utc)
                return value;

            if (value.Kind == DateTimeKind.Local)
                return value.ToUniversalTime();

            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        private static DateTime ToBusinessLocalTime(DateTime value)
        {
            var utc = NormalizeAsUtc(value);
            return TimeZoneInfo.ConvertTimeFromUtc(utc, BusinessTimeZone);
        }

        private static TimeZoneInfo ResolveBusinessTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Central America Standard Time");
            }
            catch
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");
                }
                catch
                {
                    return TimeZoneInfo.Utc;
                }
            }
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
