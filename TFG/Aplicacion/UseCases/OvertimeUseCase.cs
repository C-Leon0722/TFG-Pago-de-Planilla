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
            if (hoursRequested <= 0 || hoursRequested > 4)
                return false;

            if (!IsValidRateType(rateType))
                return false;

            var today = DateOnly.FromDateTime(DateTime.Today);
            if (workDate < today)
                return false;

            if (workDate > today.AddDays(28))
                return false;

            var employeeValid = await _db.Employees.AnyAsync(e =>
                e.Uuid == employeeUuid &&
                e.Status == EntitiesStatus.Active &&
                e.DeletedAt == null);

            if (!employeeValid)
                return false;

            var hasRequestSameDay = await _db.OvertimeRequests
                .AnyAsync(o =>
                    o.EmployeeUuid == employeeUuid &&
                    o.RequestDate == workDate &&
                    o.DeletedAt == null &&
                    (o.Status == EntitiesStatus.Pending || o.Status == EntitiesStatus.Approved));

            if (hasRequestSameDay)
                return false;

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

            request.Status = EntitiesStatus.Approved;
            request.UpdatedAt = DateTime.UtcNow;

            var entry = new OvertimeEntry
            {
                Uuid = Guid.CreateVersion7(),
                OvertimeRequestUuid = request.Uuid,
                WorkDate = request.RequestDate,
                HoursApproved = hoursApproved,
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
