using Aplicacion.Options;
using Aplicacion.Services;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace Aplicacion.UseCases
{
    public class PayrollUseCase
    {
        private readonly TFGContext _db;
        private readonly IPayrollRuntimeSettingsService _runtimeSettingsService;
        private PayrollCROptions _options;

        public PayrollUseCase(TFGContext db, IOptions<PayrollCROptions> options, IPayrollRuntimeSettingsService runtimeSettingsService)
        {
            _db = db;
            _runtimeSettingsService = runtimeSettingsService;
            _options = options.Value;
        }

        public async Task<bool> ExecutePayroll(Guid payrollPeriodUuid)
        {
            _options = await _runtimeSettingsService.GetAsync();

            var period = await _db.PayrollPeriods
                .FirstOrDefaultAsync(p =>
                    p.Uuid == payrollPeriodUuid &&
                    p.Status == EntitiesStatus.Pending &&
                    p.DeletedAt == null);

            if (period is null)
                return false;

            var runNo = await _db.PayrollRuns
                .CountAsync(r => r.PeriodUuid == period.Uuid) + 1;

            var run = new PayrollRun
            {
                Uuid = Guid.CreateVersion7(),
                PeriodUuid = period.Uuid,
                RunNo = runNo,
                ExecutedAt = DateTime.UtcNow,
                Status = EntitiesStatus.Approved,
                CreatedAt = DateTime.UtcNow
            };

            _db.PayrollRuns.Add(run);

            var employees = await _db.Employees
                .Where(e =>
                    e.Status == EntitiesStatus.Active &&
                    e.DeletedAt == null &&
                    e.HireDate <= period.EndDate)
                .ToListAsync();

            foreach (var employee in employees)
            {
                await GeneratePayslip(run, period, employee);
            }

            period.Status = EntitiesStatus.Approved;
            period.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return true;
        }

        private async Task GeneratePayslip(PayrollRun run, PayrollPeriod period, Employee employee)
        {
            decimal gross = 0;
            decimal deductions = 0;

            var payslip = new Payslip
            {
                Uuid = Guid.CreateVersion7(),
                PayrollRunUuid = run.Uuid,
                EmployeeUuid = employee.Uuid,
                CreatedAt = DateTime.UtcNow
            };

            _db.Payslips.Add(payslip);

            var contract = await _db.EmploymentContracts
                .Where(c =>
                    c.EmployeeUuid == employee.Uuid &&
                    c.DeletedAt == null &&
                    c.StartDate <= period.EndDate &&
                    (c.EndDate == null || c.EndDate >= period.StartDate))
                .OrderByDescending(c => c.StartDate)
                .FirstOrDefaultAsync();

            if (contract != null)
            {
                var baseSalaryForPeriod = await CalculateBaseSalaryByAttendance(employee.Uuid, period, contract.BaseSalary, contract.WorkScheduleUu);
                gross += baseSalaryForPeriod;

                var incapacityAdjustment = await CalculateIncapacityAdjustment(employee.Uuid, period, baseSalaryForPeriod);
                gross -= incapacityAdjustment;
                if (gross < 0)
                    gross = 0;

                _db.PayslipEarnings.Add(new PayslipEarning
                {
                    Uuid = Guid.CreateVersion7(),
                    PayslipUuid = payslip.Uuid,
                    EarningTypeUuid = await GetBaseSalaryEarningType(),
                    Units = 1,
                    Rate = baseSalaryForPeriod,
                    Amount = gross
                });
            }

            var currentCutoff = GetPeriodCutoff(period);
            var previousCutoff = await GetPreviousPeriodCutoff(period);

            var overtimeEntries = await _db.OvertimeEntries
                .Where(o =>
                    o.OvertimeRequestUu.EmployeeUuid == employee.Uuid &&
                    o.OvertimeRequestUu.Status == EntitiesStatus.Approved &&
                    o.OvertimeRequestUu.UpdatedAt.HasValue &&
                    o.OvertimeRequestUu.UpdatedAt.Value > previousCutoff &&
                    o.OvertimeRequestUu.UpdatedAt.Value <= currentCutoff &&
                    o.WorkDate <= period.EndDate)
                .ToListAsync();

            var mandatoryHolidayDates = await _db.Holidays
                .AsNoTracking()
                .Where(h =>
                    h.CompanyUuid == employee.CompanyUuid &&
                    h.IsMandatory &&
                    h.DeletedAt == null &&
                    h.Date >= period.StartDate &&
                    h.Date <= period.EndDate)
                .Select(h => h.Date)
                .ToListAsync();

            var holidaySet = mandatoryHolidayDates.ToHashSet();

            if (contract is not null)
            {
                foreach (var overtime in overtimeEntries)
                {
                    var hourlyRate = contract.BaseSalary / 240m;
                    var isMandatoryHoliday = holidaySet.Contains(overtime.WorkDate);
                    var multiplier = GetOvertimeMultiplier(overtime.RateType, isMandatoryHoliday);
                    var amount = overtime.HoursApproved * hourlyRate * multiplier;

                    gross += amount;

                    _db.PayslipEarnings.Add(new PayslipEarning
                    {
                        Uuid = Guid.CreateVersion7(),
                        PayslipUuid = payslip.Uuid,
                        EarningTypeUuid = await GetOvertimeEarningType(),
                        Units = overtime.HoursApproved,
                        Rate = hourlyRate * multiplier,
                        Amount = amount
                    });
                }
            }

            deductions += await ApplyStatutoryDeductions(
                payslip.Uuid,
                gross
            );

            deductions += await ApplyEmployeeDeductions(
                payslip.Uuid,
                employee.Uuid,
                period,
                gross
            );

            payslip.GrossEarnings = gross;
            payslip.TotalDeductions = deductions;
        }

        private async Task<decimal> CalculateIncapacityAdjustment(Guid employeeUuid, PayrollPeriod period, decimal periodBaseSalary)
        {
            var incapacityTypeUuid = await _db.LeaveTypes
                .Where(lt => lt.Code == "INC" && lt.DeletedAt == null)
                .Select(lt => (Guid?)lt.Uuid)
                .FirstOrDefaultAsync();

            if (!incapacityTypeUuid.HasValue)
                return 0m;

            var incapacityRequests = await _db.LeaveRequests
                .AsNoTracking()
                .Where(lr => lr.EmployeeUuid == employeeUuid && lr.LeaveTypeUuid == incapacityTypeUuid.Value)
                .Where(lr => lr.Status == EntitiesStatus.Approved && lr.DeletedAt == null)
                .Where(lr => lr.StartDate <= period.EndDate && lr.EndDate >= period.StartDate)
                .ToListAsync();

            var incapacityDays = 0;
            foreach (var leave in incapacityRequests)
            {
                var start = leave.StartDate < period.StartDate ? period.StartDate : leave.StartDate;
                var end = leave.EndDate > period.EndDate ? period.EndDate : leave.EndDate;
                if (end >= start)
                    incapacityDays += (end.DayNumber - start.DayNumber) + 1;
            }

            if (incapacityDays <= 0)
                return 0m;

            var paidAtHalfDays = Math.Min(incapacityDays, 3);
            var unpaidDays = Math.Max(incapacityDays - 3, 0);
            var periodDays = (period.EndDate.DayNumber - period.StartDate.DayNumber) + 1;
            var dailyRate = periodDays > 0 ? periodBaseSalary / periodDays : 0m;

            var halfPayReduction = dailyRate * paidAtHalfDays * 0.5m;
            var noPayReduction = dailyRate * unpaidDays;
            return halfPayReduction + noPayReduction;
        }

        private async Task<decimal> CalculateBaseSalaryByAttendance(Guid employeeUuid, PayrollPeriod period, decimal contractBaseSalary, WorkSchedule schedule)
        {
            var attendanceRows = await _db.Attendances
                .AsNoTracking()
                .Where(a => a.EmployeeUuid == employeeUuid && a.DeletedAt == null)
                .Where(a => a.WorkDate >= period.StartDate && a.WorkDate <= period.EndDate)
                .ToListAsync();

            if (!attendanceRows.Any())
                return contractBaseSalary;

            var actualHoursWorked = attendanceRows.Sum(a => a.HoursWorked ?? 0m);

            var scheduleDailyHours = GetScheduleDailyHours(schedule.DayStart, schedule.DayEnd);
            var workDays = 0;
            for (var day = period.StartDate; day <= period.EndDate; day = day.AddDays(1))
            {
                if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                    continue;

                workDays++;
            }

            var expectedHours = scheduleDailyHours * workDays;
            if (expectedHours <= 0)
                return contractBaseSalary;

            var ratio = actualHoursWorked / expectedHours;
            if (ratio < 0m)
                ratio = 0m;
            if (ratio > 1m)
                ratio = 1m;

            return contractBaseSalary * ratio;
        }

        private Dictionary<string, decimal> GetStatutoryRates()
        {
            return new Dictionary<string, decimal>
            {
                { "CCSS_SEM", 0.0550m },
                { "CCSS_IVM", 0.0433m },
                { "BANCO_POPULAR_EMP", 0.0100m }
            };
        }

        private async Task<decimal> ApplyStatutoryDeductions(Guid payslipUuid, decimal gross)
        {
            decimal total = 0;
            var statutoryRates = GetStatutoryRates();

            var deductionTypes = await _db.DeductionTypes
                .Where(d =>
                    d.Scope == "EMPLOYEE" &&
                    d.DeletedAt == null)
                .ToListAsync();

            foreach (var type in deductionTypes)
            {
                if (!statutoryRates.TryGetValue(type.Code, out var rate))
                    continue;

                var contributoryBase = GetContributoryBase(type.Code, gross);
                var amount = RoundMoney(contributoryBase * rate);
                total += amount;

                _db.PayslipDeductions.Add(new PayslipDeduction
                {
                    Uuid = Guid.CreateVersion7(),
                    PayslipUuid = payslipUuid,
                    DeductionTypeUuid = type.Uuid,
                    Amount = amount
                });
            }

            var rentaType = deductionTypes.FirstOrDefault(d => d.Code == "RENTA");
            if (rentaType is not null)
            {
                var rentaAmount = RoundMoney(CalculateIncomeTax(gross));
                if (rentaAmount > 0)
                {
                    total += rentaAmount;
                    _db.PayslipDeductions.Add(new PayslipDeduction
                    {
                        Uuid = Guid.CreateVersion7(),
                        PayslipUuid = payslipUuid,
                        DeductionTypeUuid = rentaType.Uuid,
                        Amount = rentaAmount
                    });
                }
            }

            return total;
        }

        private static decimal CalculateIncomeTax(decimal gross)
        {
            if (gross <= 922000m) return 0m;

            var taxable = gross;
            decimal tax = 0m;

            if (taxable > 4745000m)
            {
                tax += (taxable - 4745000m) * 0.25m;
                taxable = 4745000m;
            }

            if (taxable > 2373000m)
            {
                tax += (taxable - 2373000m) * 0.20m;
                taxable = 2373000m;
            }

            if (taxable > 1352000m)
            {
                tax += (taxable - 1352000m) * 0.15m;
                taxable = 1352000m;
            }

            if (taxable > 922000m)
            {
                tax += (taxable - 922000m) * 0.10m;
            }

            return tax;
        }

        private async Task<decimal> ApplyEmployeeDeductions(Guid payslipUuid, Guid employeeUuid, PayrollPeriod period, decimal gross)
        {
            decimal total = 0;
            var statutoryRates = GetStatutoryRates();

            var deductions = await _db.EmployeeDeductions
                .Include(ed => ed.DeductionTypeUu)
                .Where(ed =>
                    ed.EmployeeUuid == employeeUuid &&
                    ed.Status == EntitiesStatus.Active &&
                    ed.DeletedAt == null &&
                    ed.StartDate <= period.EndDate &&
                    (ed.EndDate == null || ed.EndDate >= period.StartDate))
                .ToListAsync();

            foreach (var deduction in deductions)
            {
                if (deduction.DeductionTypeUu is not null && statutoryRates.ContainsKey(deduction.DeductionTypeUu.Code))
                    continue;

                var amount = deduction.Amount;

                if (TryGetPercentageRateFromCode(deduction.DeductionTypeUu?.Code, out var percentageRate))
                {
                    amount = RoundMoney(gross * (percentageRate / 100m));
                }

                total += amount;

                _db.PayslipDeductions.Add(new PayslipDeduction
                {
                    Uuid = Guid.CreateVersion7(),
                    PayslipUuid = payslipUuid,
                    DeductionTypeUuid = deduction.DeductionTypeUuid,
                    Amount = amount
                });
            }

            return total;
        }

        #region Helpers

        private decimal RoundMoney(decimal value)
            => Math.Round(value, 2, MidpointRounding.AwayFromZero);

        private static decimal GetScheduleDailyHours(TimeOnly dayStart, TimeOnly dayEnd)
        {
            var start = dayStart.ToTimeSpan();
            var end = dayEnd.ToTimeSpan();

            var duration = end - start;
            if (duration < TimeSpan.Zero)
                duration += TimeSpan.FromHours(24);

            return (decimal)duration.TotalHours;
        }

        private decimal GetContributoryBase(string deductionCode, decimal gross)
        {
            if (!_options.SocialSecurity.ApplyMinimumContributoryBase)
                return gross;

            if (_options.SocialSecurity.ActiveMinimumContributoryBaseExceptions.Any())
                return gross;

            return deductionCode switch
            {
                "CCSS_SEM" => Math.Max(gross, _options.SocialSecurity.MinimumContributoryBaseCrc.Sem),
                "CCSS_IVM" => Math.Max(gross, _options.SocialSecurity.MinimumContributoryBaseCrc.Ivm),
                _ => gross
            };
        }

        private decimal GetOvertimeMultiplier(string rateType, bool isMandatoryHoliday)
        {
            if (isMandatoryHoliday)
            {
                return rateType switch
                {
                    "OVERTIME_3_0" => _options.HolidayRules.MandatoryPaidHolidayWorked.BaseMultiplier
                        * _options.HolidayRules.MandatoryPaidHolidayWorked.OvertimeMultiplierAdditional,
                    "OVERTIME_2_0" => _options.HolidayRules.MandatoryPaidHolidayWorked.BaseMultiplier,
                    "OVERTIME_1_5" => _options.HolidayRules.MandatoryPaidHolidayWorked.BaseMultiplier,
                    _ => _options.HolidayRules.MandatoryPaidHolidayWorked.BaseMultiplier
                };
            }

            return rateType switch
            {
                "OVERTIME_1_5" => _options.WorktimeRules.Overtime.Multiplier,
                "OVERTIME_2_0" => 2.0m,
                "OVERTIME_3_0" => 3.0m,
                _ => _options.WorktimeRules.Overtime.Multiplier
            };
        }

        private async Task<Guid> GetBaseSalaryEarningType()
            => await _db.EarningTypes
                .Where(e => e.Code == "BASE")
                .Select(e => e.Uuid)
                .FirstAsync();

        private async Task<Guid> GetOvertimeEarningType()
            => await _db.EarningTypes
                .Where(e => e.Code == "OT")
                .Select(e => e.Uuid)
                .FirstAsync();

        private static bool TryGetPercentageRateFromCode(string? deductionCode, out decimal percentage)
        {
            percentage = 0;

            if (string.IsNullOrWhiteSpace(deductionCode))
                return false;

            var normalized = deductionCode.Trim().ToUpperInvariant();

            if (normalized.EndsWith("%"))
            {
                var valuePart = normalized.TrimEnd('%');
                var separators = new[] { '_', '-', ':' };
                var candidate = valuePart.Split(separators, StringSplitOptions.RemoveEmptyEntries).LastOrDefault();

                if (!string.IsNullOrWhiteSpace(candidate) &&
                    decimal.TryParse(candidate.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
                {
                    percentage = parsed;
                    return parsed > 0;
                }
            }

            if (normalized.StartsWith("PCT_") || normalized.StartsWith("PERCENT_"))
            {
                var candidate = normalized.Contains("PCT_")
                    ? normalized.Replace("PCT_", string.Empty)
                    : normalized.Replace("PERCENT_", string.Empty);

                if (decimal.TryParse(candidate.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
                {
                    percentage = parsed;
                    return parsed > 0;
                }
            }

            return false;
        }

        private DateTime GetPeriodCutoff(PayrollPeriod period)
        {
            var payDateStart = DateTime.SpecifyKind(period.PayDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            return payDateStart.AddHours(-_options.Cutoffs.OvertimeApprovalHoursBeforePayDate);
        }

        private async Task<DateTime> GetPreviousPeriodCutoff(PayrollPeriod period)
        {
            var previousPeriod = await _db.PayrollPeriods
                .AsNoTracking()
                .Where(p =>
                    p.CalendarUuid == period.CalendarUuid &&
                    p.EndDate < period.StartDate &&
                    p.DeletedAt == null)
                .OrderByDescending(p => p.EndDate)
                .FirstOrDefaultAsync();

            if (previousPeriod is null)
                return DateTime.MinValue;

            return GetPeriodCutoff(previousPeriod);
        }

        #endregion
    }
}
