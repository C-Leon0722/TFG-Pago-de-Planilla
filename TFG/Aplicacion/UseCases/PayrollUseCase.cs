using Aplicacion.Options;
using Aplicacion.Services;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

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

            await SaveRuntimeSettingsSnapshotAsync(run.Uuid, period.Uuid);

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
                .Include(c => c.WorkScheduleUu)
                .Where(c =>
                    c.EmployeeUuid == employee.Uuid &&
                    c.DeletedAt == null &&
                    c.StartDate <= period.EndDate &&
                    (c.EndDate == null || c.EndDate >= period.StartDate))
                .OrderByDescending(c => c.StartDate)
                .FirstOrDefaultAsync();

            decimal hourlyRate = 0m;

            if (contract != null)
            {
                hourlyRate = CalculateHourlyRate(contract.BaseSalary, contract.WorkScheduleUu);

                var baseSalaryForPeriod = await CalculateBaseSalaryByAttendance(employee.Uuid, period, contract.BaseSalary, contract.WorkScheduleUu);
                var totalHoursWorkedInPeriod = await GetTotalHoursWorkedInPeriod(employee.Uuid, period);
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
                    Units = totalHoursWorkedInPeriod,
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
                var overtimeHoursByDate = overtimeEntries
                    .GroupBy(o => o.WorkDate)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.HoursApproved));

                var holidayAttendances = await _db.Attendances
                    .AsNoTracking()
                    .Where(a => a.EmployeeUuid == employee.Uuid && a.DeletedAt == null)
                    .Where(a => holidaySet.Contains(a.WorkDate) && a.HoursWorked.HasValue && a.HoursWorked.Value > 0)
                    .ToListAsync();

                var scheduleDailyHours = GetScheduleDailyHours(contract.WorkScheduleUu.DayStart, contract.WorkScheduleUu.DayEnd);

                foreach (var attendance in holidayAttendances)
                {
                    var workedHoursOnHoliday = Math.Min(attendance.HoursWorked ?? 0m, scheduleDailyHours);
                    overtimeHoursByDate.TryGetValue(attendance.WorkDate, out var overtimeHolidayHours);

                    var holidayRegularHours = workedHoursOnHoliday - overtimeHolidayHours;
                    if (holidayRegularHours <= 0)
                        continue;

                    var holidayAmount = holidayRegularHours * hourlyRate * _options.HolidayRules.MandatoryPaidHolidayWorked.BaseMultiplier;
                    gross += holidayAmount;

                    _db.PayslipEarnings.Add(new PayslipEarning
                    {
                        Uuid = Guid.CreateVersion7(),
                        PayslipUuid = payslip.Uuid,
                        EarningTypeUuid = await GetOrCreateHolidayEarningType(),
                        Units = holidayRegularHours,
                        Rate = hourlyRate * _options.HolidayRules.MandatoryPaidHolidayWorked.BaseMultiplier,
                        Amount = holidayAmount
                    });
                }

                foreach (var overtime in overtimeEntries)
                {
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

            var monthlySalaryBase = contract?.BaseSalary ?? gross;

            deductions += await ApplyStatutoryDeductions(
                payslip.Uuid,
                employee.Uuid,
                period,
                gross,
                monthlySalaryBase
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
                .Where(lr => DateOnly.FromDateTime(lr.StartDate) <= period.EndDate && DateOnly.FromDateTime(lr.EndDate) >= period.StartDate)
                .ToListAsync();

            var incapacityDays = 0;
            foreach (var leave in incapacityRequests)
            {
                var start = DateOnly.FromDateTime(leave.StartDate) < period.StartDate ? period.StartDate : DateOnly.FromDateTime(leave.StartDate);
                var end = DateOnly.FromDateTime(leave.EndDate) > period.EndDate ? period.EndDate : DateOnly.FromDateTime(leave.EndDate);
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

        private async Task<decimal> CalculateBaseSalaryByAttendance(Guid employeeUuid, PayrollPeriod period, decimal contractBaseSalary, WorkSchedule? schedule)
        {
            if (schedule is null)
                return 0m;
                
            var attendanceRows = await _db.Attendances
                .AsNoTracking()
                .Where(a => a.EmployeeUuid == employeeUuid && a.DeletedAt == null)
                .Where(a => a.WorkDate >= period.StartDate && a.WorkDate <= period.EndDate)
                .ToListAsync();

            if (!attendanceRows.Any())
                return 0m;

            var actualHoursWorked = attendanceRows.Sum(a => a.HoursWorked ?? 0m);

            var scheduleDailyHours = GetScheduleDailyHours(schedule.DayStart, schedule.DayEnd);

            var unpaidLeaveHours = await _db.LeaveRequests
                .AsNoTracking()
                .Include(lr => lr.LeaveTypeUu)
                .Where(lr => lr.EmployeeUuid == employeeUuid)
                .Where(lr => lr.Status == EntitiesStatus.Approved && lr.DeletedAt == null)
                .Where(lr => DateOnly.FromDateTime(lr.StartDate) <= period.EndDate && DateOnly.FromDateTime(lr.EndDate) >= period.StartDate)
                .Where(lr => lr.LeaveTypeUu.PaidPolicy == "UNPAID")
                .SumAsync(lr => lr.TotalDays * scheduleDailyHours);

            var workDays = 0;
            for (var day = period.StartDate; day <= period.EndDate; day = day.AddDays(1))
            {
                if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                    continue;

                workDays++;
            }

            var expectedHours = scheduleDailyHours * workDays;
            if (expectedHours <= 0 || scheduleDailyHours <= 0)
                return 0m;

            var ordinaryHoursWorked = Math.Min(actualHoursWorked, expectedHours);
            var paidOrdinaryHours = ordinaryHoursWorked - unpaidLeaveHours;

            if (paidOrdinaryHours < 0m)
                paidOrdinaryHours = 0m;

            var hourlyRate = CalculateHourlyRate(contractBaseSalary, schedule);
            var ordinaryPay = paidOrdinaryHours * hourlyRate;

            var maxOrdinaryPayForPeriod = expectedHours * hourlyRate;
            if (ordinaryPay > maxOrdinaryPayForPeriod)
                ordinaryPay = maxOrdinaryPayForPeriod;

            return RoundMoney(ordinaryPay);
        }

        private Dictionary<string, decimal> GetStatutoryRates()
        {
            return new Dictionary<string, decimal>
            {
                { "CCSS_SEM", _options.SocialSecurity.EmployeeDeductionsRates.CcssSem },
                { "CCSS_IVM", _options.SocialSecurity.EmployeeDeductionsRates.CcssIvm },
                { "BANCO_POPULAR_EMP", _options.SocialSecurity.EmployeeDeductionsRates.BancoPopularEmployee }
            };
        }

        private async Task<decimal> ApplyStatutoryDeductions(Guid payslipUuid, Guid employeeUuid, PayrollPeriod period, decimal gross, decimal monthlySalaryBase)
        {
            decimal total = 0;
            var statutoryRates = GetStatutoryRates();

            var semBaseMonthly = await GetContributoryBase("CCSS_SEM", monthlySalaryBase, employeeUuid, period);
            var ivmBaseMonthly = await GetContributoryBase("CCSS_IVM", monthlySalaryBase, employeeUuid, period);

            var ccssBpopMonthlyTotal =
                RoundMoney(semBaseMonthly * statutoryRates["CCSS_SEM"]) +
                RoundMoney(ivmBaseMonthly * statutoryRates["CCSS_IVM"]) +
                RoundMoney(monthlySalaryBase * statutoryRates["BANCO_POPULAR_EMP"]);

            var ccssBpopAssignedForPeriod = await AssignMonthlyDeductionForPeriod(employeeUuid, period, "CCSS_BPOP_TOTAL", ccssBpopMonthlyTotal);

            if (ccssBpopAssignedForPeriod > 0)
            {
                total += ccssBpopAssignedForPeriod;

                _db.PayslipDeductions.Add(new PayslipDeduction
                {
                    Uuid = Guid.CreateVersion7(),
                    PayslipUuid = payslipUuid,
                    DeductionTypeUuid = await GetOrCreateDeductionType("CCSS_BPOP_TOTAL", "CCSS + Banco Popular (Trabajador)", "EMPLOYEE"),
                    Amount = ccssBpopAssignedForPeriod
                });
            }

            var rentaAmount = await CalculateAssignedIncomeTaxForPeriod(employeeUuid, period, gross);
            if (rentaAmount > 0)
            {
                total += rentaAmount;

                _db.PayslipDeductions.Add(new PayslipDeduction
                {
                    Uuid = Guid.CreateVersion7(),
                    PayslipUuid = payslipUuid,
                    DeductionTypeUuid = await GetOrCreateDeductionType("RENTA", "Impuesto sobre la Renta", "EMPLOYEE"),
                    Amount = rentaAmount
                });
            }

            return total;
        }

        private async Task<decimal> CalculateAssignedIncomeTaxForPeriod(Guid employeeUuid, PayrollPeriod period, decimal currentGross)
        {
            var monthStart = new DateOnly(period.StartDate.Year, period.StartDate.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var monthPeriods = await _db.PayrollPeriods
                .AsNoTracking()
                .Where(p =>
                    p.CalendarUuid == period.CalendarUuid &&
                    p.DeletedAt == null &&
                    p.StartDate <= monthEnd &&
                    p.EndDate >= monthStart)
                .OrderBy(p => p.StartDate)
                .ToListAsync();

            if (!monthPeriods.Any())
                return 0m;

            var currentIndex = monthPeriods.FindIndex(p => p.Uuid == period.Uuid);
            if (currentIndex < 0)
                currentIndex = 0;

            var previousPeriodUuids = monthPeriods
                .Take(currentIndex)
                .Select(p => p.Uuid)
                .ToList();

            var previousGross = previousPeriodUuids.Count == 0
                ? 0m
                : await _db.Payslips
                    .AsNoTracking()
                    .Where(ps => ps.EmployeeUuid == employeeUuid && previousPeriodUuids.Contains(ps.PayrollRunUu.PeriodUuid))
                    .SumAsync(ps => ps.GrossEarnings);

            var remainingPeriodsCount = monthPeriods.Count - currentIndex;
            if (remainingPeriodsCount <= 0)
                remainingPeriodsCount = 1;

            var estimatedMonthlyGross = previousGross + (currentGross * remainingPeriodsCount);
            var monthlyTax = CalculateMonthlyIncomeTax(estimatedMonthlyGross);

            var rentaTypeUuid = await _db.DeductionTypes
                .AsNoTracking()
                .Where(d => d.Code == "RENTA" && d.Scope == "EMPLOYEE" && d.DeletedAt == null)
                .Select(d => (Guid?)d.Uuid)
                .FirstOrDefaultAsync();

            var assignedTaxBeforeCurrent = 0m;

            if (rentaTypeUuid.HasValue && previousPeriodUuids.Count > 0)
            {
                assignedTaxBeforeCurrent = await _db.PayslipDeductions
                    .AsNoTracking()
                    .Where(pd => pd.DeductionTypeUuid == rentaTypeUuid.Value)
                    .Where(pd => pd.PayslipUu.EmployeeUuid == employeeUuid)
                    .Where(pd => previousPeriodUuids.Contains(pd.PayslipUu.PayrollRunUu.PeriodUuid))
                    .SumAsync(pd => pd.Amount);
            }

            var pendingTax = monthlyTax - assignedTaxBeforeCurrent;
            if (pendingTax < 0)
                pendingTax = 0m;

            var assignedNow = RoundMoney(pendingTax / remainingPeriodsCount);
            if (assignedNow < 0)
                assignedNow = 0m;

            return assignedNow;
        }

        private decimal CalculateMonthlyIncomeTax(decimal monthlyGross)
        {
            if (monthlyGross <= 0)
                return 0m;

            var orderedBrackets = _options.IncomeTax.MonthlyBrackets
                .OrderBy(b => b.UpTo == 0m ? decimal.MaxValue : b.UpTo)
                .ToList();

            decimal tax = 0m;
            decimal lowerLimit = 0m;

            foreach (var bracket in orderedBrackets)
            {
                var upperLimit = bracket.UpTo == 0m ? decimal.MaxValue : bracket.UpTo;

                if (monthlyGross <= lowerLimit)
                    break;

                var taxableInBracket = Math.Min(monthlyGross, upperLimit) - lowerLimit;
                if (taxableInBracket > 0)
                    tax += taxableInBracket * bracket.Rate;

                lowerLimit = upperLimit;
            }

            return RoundMoney(Math.Max(tax, 0m));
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

        private async Task<decimal> GetContributoryBase(string deductionCode, decimal gross, Guid employeeUuid, PayrollPeriod period)
        {
            if (!_options.SocialSecurity.ApplyMinimumContributoryBase)
                return gross;

            var hasException = await HasMinimumContributoryBaseException(employeeUuid, period);
            if (hasException)
                return gross;

            return deductionCode switch
            {
                "CCSS_SEM" => Math.Max(gross, _options.SocialSecurity.MinimumContributoryBaseCrc.Sem),
                "CCSS_IVM" => Math.Max(gross, _options.SocialSecurity.MinimumContributoryBaseCrc.Ivm),
                _ => gross
            };
        }

        private async Task<bool> HasMinimumContributoryBaseException(Guid employeeUuid, PayrollPeriod period)
        {
            var exceptionRules = _options.SocialSecurity.ActiveMinimumContributoryBaseExceptions;
            if (exceptionRules is null || exceptionRules.Count == 0)
                return false;

            var normalized = exceptionRules
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim().ToUpperInvariant())
                .ToHashSet();

            var monthStart = new DateOnly(period.StartDate.Year, period.StartDate.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            if (normalized.Contains("HIRED_OR_TERMINATED_WITHIN_MONTH") ||
                normalized.Contains("PARTIAL_MONTH_ENTRY_EXIT"))
            {
                var hiredInMonth = await _db.Employees
                    .AsNoTracking()
                    .AnyAsync(e => e.Uuid == employeeUuid && e.HireDate >= monthStart && e.HireDate <= monthEnd);

                var terminatedInMonth = await _db.Terminations
                    .AsNoTracking()
                    .AnyAsync(t => t.EmployeeUuid == employeeUuid && t.TerminationDate >= monthStart && t.TerminationDate <= monthEnd);

                if (hiredInMonth || terminatedInMonth)
                    return true;
            }

            if (normalized.Contains("MORE_THAN_15_DAYS_UNPAID_OR_INCAPACITY"))
            {
                var affectedLeaveDays = await _db.LeaveRequests
                    .AsNoTracking()
                    .Include(lr => lr.LeaveTypeUu)
                    .Where(lr => lr.EmployeeUuid == employeeUuid)
                    .Where(lr => lr.Status == EntitiesStatus.Approved && lr.DeletedAt == null)
                    .Where(lr => DateOnly.FromDateTime(lr.StartDate) <= monthEnd && DateOnly.FromDateTime(lr.EndDate) >= monthStart)
                    .Where(lr => lr.LeaveTypeUu.PaidPolicy == "UNPAID" || lr.LeaveTypeUu.Code == "INC")
                    .SumAsync(lr => lr.TotalDays);

                if (affectedLeaveDays > 15m)
                    return true;
            }

            return false;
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

        private async Task<Guid> GetOrCreateHolidayEarningType()
        {
            var existing = await _db.EarningTypes
                .Where(e => e.Code == "HOLIDAY" && e.DeletedAt == null)
                .Select(e => (Guid?)e.Uuid)
                .FirstOrDefaultAsync();

            if (existing.HasValue)
                return existing.Value;

            var type = new EarningType
            {
                Uuid = Guid.CreateVersion7(),
                Code = "HOLIDAY",
                Name = "Trabajo en feriado",
                CreatedAt = DateTime.UtcNow
            };

            _db.EarningTypes.Add(type);
            await _db.SaveChangesAsync();
            return type.Uuid;
        }

        private decimal CalculateHourlyRate(decimal monthlySalary, WorkSchedule? schedule)
        {
            if (schedule is null)
                return 0m;
                
            var dailyHours = GetScheduleDailyHours(schedule.DayStart, schedule.DayEnd);
            if (dailyHours <= 0)
                return 0m;

            var dailySalary = monthlySalary / 30m;
            return dailySalary / dailyHours;
        }

        private async Task<Guid> GetOrCreateDeductionType(string code, string name, string scope)
        {
            var existing = await _db.DeductionTypes
                .Where(d => d.Code == code && d.Scope == scope && d.DeletedAt == null)
                .Select(d => (Guid?)d.Uuid)
                .FirstOrDefaultAsync();

            if (existing.HasValue)
                return existing.Value;

            var type = new DeductionType
            {
                Uuid = Guid.CreateVersion7(),
                Code = code,
                Name = name,
                Scope = scope,
                CreatedAt = DateTime.UtcNow
            };

            _db.DeductionTypes.Add(type);
            await _db.SaveChangesAsync();
            return type.Uuid;
        }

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

        private async Task SaveRuntimeSettingsSnapshotAsync(Guid payrollRunUuid, Guid payrollPeriodUuid)
        {
            var snapshotsDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Data", "payroll-runtime-snapshots");
            if (!Directory.Exists(snapshotsDirectory))
                Directory.CreateDirectory(snapshotsDirectory);

            var settingsJson = JsonSerializer.Serialize(_options, new JsonSerializerOptions { WriteIndented = true });
            var hash = ComputeSha256(settingsJson);

            var payload = new
            {
                PayrollRunUuid = payrollRunUuid,
                PayrollPeriodUuid = payrollPeriodUuid,
                CapturedAtUtc = DateTime.UtcNow,
                SettingsHash = hash,
                Settings = _options
            };

            var filePath = Path.Combine(snapshotsDirectory, $"payroll-settings-{payrollRunUuid}.json");
            var payloadJson = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(filePath, payloadJson);
        }

        private static string ComputeSha256(string content)
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            var hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash);
        }

        private async Task<decimal> AssignMonthlyDeductionForPeriod(Guid employeeUuid, PayrollPeriod period, string deductionCode, decimal monthlyAmount)
        {
            if (monthlyAmount <= 0)
                return 0m;

            var monthStart = new DateOnly(period.StartDate.Year, period.StartDate.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var monthPeriods = await _db.PayrollPeriods
                .AsNoTracking()
                .Where(p =>
                    p.CalendarUuid == period.CalendarUuid &&
                    p.DeletedAt == null &&
                    p.StartDate <= monthEnd &&
                    p.EndDate >= monthStart)
                .OrderBy(p => p.StartDate)
                .ToListAsync();

            if (!monthPeriods.Any())
                return 0m;

            var currentIndex = monthPeriods.FindIndex(p => p.Uuid == period.Uuid);
            if (currentIndex < 0)
                currentIndex = 0;

            var previousPeriodUuids = monthPeriods
                .Take(currentIndex)
                .Select(p => p.Uuid)
                .ToList();

            var deductionTypeUuid = await _db.DeductionTypes
                .AsNoTracking()
                .Where(d => d.Code == deductionCode && d.Scope == "EMPLOYEE" && d.DeletedAt == null)
                .Select(d => (Guid?)d.Uuid)
                .FirstOrDefaultAsync();

            var assignedBeforeCurrent = 0m;

            if (deductionTypeUuid.HasValue && previousPeriodUuids.Count > 0)
            {
                assignedBeforeCurrent = await _db.PayslipDeductions
                    .AsNoTracking()
                    .Where(pd => pd.DeductionTypeUuid == deductionTypeUuid.Value)
                    .Where(pd => pd.PayslipUu.EmployeeUuid == employeeUuid)
                    .Where(pd => previousPeriodUuids.Contains(pd.PayslipUu.PayrollRunUu.PeriodUuid))
                    .SumAsync(pd => pd.Amount);
            }

            var pendingAmount = monthlyAmount - assignedBeforeCurrent;
            if (pendingAmount < 0)
                pendingAmount = 0m;

            var remainingPeriodsCount = monthPeriods.Count - currentIndex;
            if (remainingPeriodsCount <= 0)
                remainingPeriodsCount = 1;

            var assignedNow = RoundMoney(pendingAmount / remainingPeriodsCount);
            if (assignedNow < 0)
                assignedNow = 0m;

            return assignedNow;
        }
        #endregion

        private async Task<decimal> GetTotalHoursWorkedInPeriod(Guid employeeUuid, PayrollPeriod period)
        {
            var totalHours = await _db.Attendances
                .AsNoTracking()
                .Where(a => a.EmployeeUuid == employeeUuid && a.DeletedAt == null)
                .Where(a => a.WorkDate >= period.StartDate && a.WorkDate <= period.EndDate)
                .SumAsync(a => a.HoursWorked ?? 0m);

            return Math.Max(totalHours, 0m);
        }
    }
}
