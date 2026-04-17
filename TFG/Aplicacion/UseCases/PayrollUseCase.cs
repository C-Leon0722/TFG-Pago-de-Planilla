using Aplicacion.DTOs.Payrolls;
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
        private static readonly HashSet<string> AutoCalculatedDeductionCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            "CCSS_SEM",
            "CCSS_IVM",
            "BANCO_POPULAR_EMP",
            "CCSS_BPOP_TOTAL",
            "RENTA"
        };

        public PayrollUseCase(TFGContext db, IOptions<PayrollCROptions> options, IPayrollRuntimeSettingsService runtimeSettingsService)
        {
            _db = db;
            _runtimeSettingsService = runtimeSettingsService;
            _options = options.Value;
        }

        public async Task<bool> ExecutePayroll(Guid payrollPeriodUuid)
        {
            return await ExecutePayroll(payrollPeriodUuid, enforceCurrentPeriodOnly: true);
        }

        public async Task<bool> ExecutePayroll(Guid payrollPeriodUuid, bool enforceCurrentPeriodOnly)
        {
            _options = await _runtimeSettingsService.GetAsync();

            var period = await _db.PayrollPeriods
                .FirstOrDefaultAsync(p =>
                    p.Uuid == payrollPeriodUuid &&
                    p.Status == EntitiesStatus.Pending &&
                    p.DeletedAt == null);

            if (period is null)
                return false;

            if (enforceCurrentPeriodOnly)
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                if (today < period.StartDate || today > period.EndDate)
                    return false;
            }

            var employees = await _db.Employees
                .Include(e => e.PersonUu)
                .Where(e =>
                    e.Status == EntitiesStatus.Active &&
                    e.DeletedAt == null &&
                    e.HireDate <= period.EndDate &&
                    e.PersonUu.Email != "admin@kaiconstrucciones.cr")
                .ToListAsync();

            if (!employees.Any())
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
                    .GroupBy(e => e.WorkDate)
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

                // Agrupar todas las horas extra en una sola línea
                if (overtimeEntries.Any())
                {
                    decimal totalOvertimeHours = 0m;
                    decimal totalOvertimeAmount = 0m;

                    foreach (var overtime in overtimeEntries)
                    {
                        var isMandatoryHoliday = holidaySet.Contains(overtime.WorkDate);
                        var multiplier = GetOvertimeMultiplier(overtime.RateType, isMandatoryHoliday);
                        var amount = overtime.HoursApproved * hourlyRate * multiplier;

                        totalOvertimeHours += overtime.HoursApproved;
                        totalOvertimeAmount += amount;
                    }

                    gross += totalOvertimeAmount;

                    // Agregar una sola línea con todas las horas extra
                    _db.PayslipEarnings.Add(new PayslipEarning
                    {
                        Uuid = Guid.CreateVersion7(),
                        PayslipUuid = payslip.Uuid,
                        EarningTypeUuid = await GetOvertimeEarningType(),
                        Units = totalOvertimeHours,
                        Rate = totalOvertimeAmount / totalOvertimeHours, // Tarifa promedio ponderada
                        Amount = totalOvertimeAmount
                    });
                }
            }

            var monthlySalaryBase = contract?.BaseSalary ?? gross;

            if (gross > 0)
            {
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
            }

            deductions = await CapPersistedDeductionsToGrossAsync(payslip.Uuid, gross, deductions);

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

            var workDaysOfWeek = ParseWorkDays(schedule.DaysOfWeek);
            
            var workDays = 0;
            for (var day = period.StartDate; day <= period.EndDate; day = day.AddDays(1))
            {
                if (workDaysOfWeek.Contains(day.DayOfWeek))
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

            var ccssBpopAssignedForPeriod = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(
                gross,
                new EmployeeDeductionsRatesOptions
                {
                    CcssSem = statutoryRates["CCSS_SEM"],
                    CcssIvm = statutoryRates["CCSS_IVM"],
                    BancoPopularEmployee = statutoryRates["BANCO_POPULAR_EMP"]
                });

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

            var person = await _db.Employees
                .AsNoTracking()
                .Where(e => e.Uuid == employeeUuid)
                .Select(e => new { e.PersonUu!.ValidChildrenCount, e.PersonUu!.SpouseCredit })
                .FirstOrDefaultAsync();

            var monthlyTax = CalculateMonthlyIncomeTax(estimatedMonthlyGross,
                person?.ValidChildrenCount ?? 0,
                person?.SpouseCredit ?? false);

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

        private decimal CalculateMonthlyIncomeTax(decimal monthlyGross, int validChildrenCount, bool spouseCredit)
        {
            return PayrollCalculationService.CalculateMonthlyIncomeTax(monthlyGross, _options.IncomeTax.MonthlyBrackets, validChildrenCount, spouseCredit);
        }

        private async Task<decimal> ApplyEmployeeDeductions(Guid payslipUuid, Guid employeeUuid, PayrollPeriod period, decimal gross)
        {
            decimal total = 0;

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
                var code = deduction.DeductionTypeUu?.Code;
                if (!string.IsNullOrWhiteSpace(code) && AutoCalculatedDeductionCodes.Contains(code))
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

        private static HashSet<DayOfWeek> ParseWorkDays(string? daysOfWeek)
        {
            var result = new HashSet<DayOfWeek>();
            
            if (string.IsNullOrWhiteSpace(daysOfWeek))
                return result;

            var days = daysOfWeek.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            
            foreach (var day in days)
            {
                var normalized = day.ToUpperInvariant();
                var dayOfWeek = normalized switch
                {
                    "L" or "LU" or "LUN" or "LUNES" => DayOfWeek.Monday,
                    "MA" or "MAR" or "MARTES" => DayOfWeek.Tuesday,
                    "MI" or "MIE" or "MIÉRCOLES" or "MIERCOLES" => DayOfWeek.Wednesday,
                    "J" or "JU" or "JUE" or "JUEVES" => DayOfWeek.Thursday,
                    "V" or "VI" or "VIE" or "VIERNES" => DayOfWeek.Friday,
                    "S" or "SA" or "SÁB" or "SAB" or "SÁBADO" or "SABADO" => DayOfWeek.Saturday,
                    "D" or "DO" or "DOM" or "DOMINGO" => DayOfWeek.Sunday,
                    _ => (DayOfWeek?)null
                };

                if (dayOfWeek.HasValue)
                    result.Add(dayOfWeek.Value);
            }

            return result;
        }

        public async Task<PayrollPreviewDTO?> PreviewPayroll(Guid payrollPeriodUuid)
        {
            _options = await _runtimeSettingsService.GetAsync();

            var period = await _db.PayrollPeriods
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.Uuid == payrollPeriodUuid &&
                    p.DeletedAt == null);

            if (period is null)
                return null;

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var isCurrentPeriod = today >= period.StartDate && today <= period.EndDate;

            if (isCurrentPeriod && period.Status == EntitiesStatus.Pending)
            {
                var employees = await _db.Employees
                    .Include(e => e.PersonUu)
                    .Include(e => e.DepartmentUu)
                    .Where(e =>
                        e.Status == EntitiesStatus.Active &&
                        e.DeletedAt == null &&
                        e.HireDate <= period.EndDate &&
                        e.PersonUu.Email != "admin@kaiconstrucciones.cr")
                    .ToListAsync();

                var preview = new PayrollPreviewDTO
                {
                    PeriodUuid = period.Uuid,
                    PeriodNo = period.PeriodNo,
                    StartDate = period.StartDate,
                    EndDate = period.EndDate,
                    Payslips = new List<PayslipPreviewDTO>()
                };

                foreach (var employee in employees)
                {
                    var payslipPreview = await CalculatePayslipPreview(period, employee);
                    preview.Payslips.Add(payslipPreview);
                }

                preview.TotalGrossEarnings = preview.Payslips.Sum(p => p.GrossEarnings);
                preview.TotalDeductions = preview.Payslips.Sum(p => p.TotalDeductions);
                preview.TotalNetPay = preview.Payslips.Sum(p => p.NetPay);

                return preview;
            }

            return await BuildPreviewFromExecutedRun(period);
        }

        private async Task<PayrollPreviewDTO?> BuildPreviewFromExecutedRun(PayrollPeriod period)
        {
            var latestRun = await _db.PayrollRuns
                .AsNoTracking()
                .Where(r => r.PeriodUuid == period.Uuid && r.DeletedAt == null)
                .OrderByDescending(r => r.RunNo)
                .ThenByDescending(r => r.CreatedAt)
                .FirstOrDefaultAsync();

            if (latestRun is null)
                return null;

            var payslips = await _db.Payslips
                .AsNoTracking()
                .Where(p => p.PayrollRunUuid == latestRun.Uuid && p.DeletedAt == null)
                .Include(p => p.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Include(p => p.EmployeeUu)
                    .ThenInclude(e => e.DepartmentUu)
                .Include(p => p.PayslipEarnings)
                    .ThenInclude(e => e.EarningTypeUu)
                .Include(p => p.PayslipDeductions)
                    .ThenInclude(d => d.DeductionTypeUu)
                .OrderBy(p => p.EmployeeUu.PersonUu.LastName)
                .ThenBy(p => p.EmployeeUu.PersonUu.FirstName)
                .ToListAsync();

            var preview = new PayrollPreviewDTO
            {
                PeriodUuid = period.Uuid,
                PeriodNo = period.PeriodNo,
                StartDate = period.StartDate,
                EndDate = period.EndDate,
                Payslips = payslips.Select(p => {
                    var childCount = p.EmployeeUu.PersonUu.ValidChildrenCount ?? 0;
                    var hasSpouse = p.EmployeeUu.PersonUu.SpouseCredit == true;
                    return new PayslipPreviewDTO
                    {
                        EmployeeUuid = p.EmployeeUuid,
                        EmployeeName = $"{p.EmployeeUu.PersonUu.FirstName} {p.EmployeeUu.PersonUu.LastName}",
                        EmployeeEmail = p.EmployeeUu.PersonUu.Email,
                        DepartmentName = p.EmployeeUu.DepartmentUu?.Name ?? "Sin departamento",
                        GrossEarnings = p.GrossEarnings,
                        TotalDeductions = p.TotalDeductions,
                        ValidChildrenCount = childCount,
                        HasSpouseCredit = hasSpouse,
                        ChildrenCreditAmount = childCount * _options.IncomeTax.FamilyCredits.PerChildCredit,
                        SpouseCreditAmount = hasSpouse ? _options.IncomeTax.FamilyCredits.SpouseCredit : 0m,
                        NetPay = p.GrossEarnings - p.TotalDeductions,
                        Earnings = p.PayslipEarnings
                            .OrderBy(e => e.EarningTypeUu.Name)
                            .Select(e => new EarningLineDTO
                            {
                                TypeName = e.EarningTypeUu.Name,
                            Units = e.Units,
                            Rate = e.Rate,
                            Amount = e.Amount
                        })
                        .ToList(),
                    Deductions = p.PayslipDeductions
                        .OrderBy(d => d.DeductionTypeUu.Name)
                        .Select(d => new DeductionLineDTO
                        {
                            TypeName = d.DeductionTypeUu.Name,
                            Amount = d.Amount
                        })
                        .ToList()
                    };
                }).ToList()
            };

            preview.TotalGrossEarnings = preview.Payslips.Sum(p => p.GrossEarnings);
            preview.TotalDeductions = preview.Payslips.Sum(p => p.TotalDeductions);
            preview.TotalNetPay = preview.Payslips.Sum(p => p.NetPay);

            return preview;
        }

        private async Task<PayslipPreviewDTO> CalculatePayslipPreview(PayrollPeriod period, Employee employee)
        {
            decimal gross = 0;
            decimal totalDeductions = 0;
            var earnings = new List<EarningLineDTO>();
            var deductions = new List<DeductionLineDTO>();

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

                var baseEarningType = await _db.EarningTypes.FirstOrDefaultAsync(et => et.Code == "BASE" && et.DeletedAt == null);
                earnings.Add(new EarningLineDTO
                {
                    TypeName = baseEarningType?.Name ?? "Salario Base",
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

                    var holidayEarningType = await _db.EarningTypes.FirstOrDefaultAsync(et => et.Code == "HOLIDAY" && et.DeletedAt == null);
                    earnings.Add(new EarningLineDTO
                    {
                        TypeName = holidayEarningType?.Name ?? "Feriado Trabajado",
                        Units = holidayRegularHours,
                        Rate = hourlyRate * _options.HolidayRules.MandatoryPaidHolidayWorked.BaseMultiplier,
                        Amount = holidayAmount
                    });
                }

                // Agrupar todas las horas extra en una sola línea
                if (overtimeEntries.Any())
                {
                    decimal totalOvertimeHours = 0m;
                    decimal totalOvertimeAmount = 0m;

                    foreach (var overtime in overtimeEntries)
                    {
                        var isMandatoryHoliday = holidaySet.Contains(overtime.WorkDate);
                        var multiplier = GetOvertimeMultiplier(overtime.RateType, isMandatoryHoliday);
                        var amount = overtime.HoursApproved * hourlyRate * multiplier;

                        totalOvertimeHours += overtime.HoursApproved;
                        totalOvertimeAmount += amount;
                    }

                    gross += totalOvertimeAmount;

                    // Agregar una sola línea con todas las horas extra
                    earnings.Add(new EarningLineDTO
                    {
                        TypeName = "Horas Extra",
                        Units = totalOvertimeHours,
                        Rate = totalOvertimeAmount / totalOvertimeHours, // Tarifa promedio ponderada
                        Amount = totalOvertimeAmount
                    });
                }
            }

            if (gross > 0)
            {
                var statutoryRates = GetStatutoryRates();

                var ccssBpopAssignedForPeriod = PayrollCalculationService.CalculateEmployeeCcssDeductionFromGross(
                    gross,
                    new EmployeeDeductionsRatesOptions
                    {
                        CcssSem = statutoryRates["CCSS_SEM"],
                        CcssIvm = statutoryRates["CCSS_IVM"],
                        BancoPopularEmployee = statutoryRates["BANCO_POPULAR_EMP"]
                    });

                var ccssType = await _db.DeductionTypes.FirstOrDefaultAsync(dt => dt.Code == "CCSS_BPOP_TOTAL" && dt.DeletedAt == null);
                AddPreviewDeductionWithCap(deductions, ccssType?.Name ?? "CCSS + Banco Popular", ccssBpopAssignedForPeriod, gross, ref totalDeductions);

                var rentaAmount = await CalculateAssignedIncomeTaxForPeriod(employee.Uuid, period, gross);
                var rentaType = await _db.DeductionTypes.FirstOrDefaultAsync(dt => dt.Code == "RENTA" && dt.DeletedAt == null);
                AddPreviewDeductionWithCap(deductions, rentaType?.Name ?? "Impuesto sobre la Renta", rentaAmount, gross, ref totalDeductions);

                var calendar = await _db.PayrollCalendars.FirstOrDefaultAsync(c => c.Uuid == period.CalendarUuid && c.DeletedAt == null);
                var employeeDeductions = await _db.EmployeeDeductions
                    .Include(ed => ed.DeductionTypeUu)
                    .Where(ed =>
                        ed.EmployeeUuid == employee.Uuid &&
                        ed.Status == EntitiesStatus.Active &&
                        ed.DeletedAt == null &&
                        ed.StartDate <= period.EndDate &&
                        (ed.EndDate == null || ed.EndDate >= period.StartDate))
                    .ToListAsync();

                foreach (var empDed in employeeDeductions)
                {
                    if (calendar != null && empDed.Frequency != calendar.Frequency)
                        continue;

                    var code = empDed.DeductionTypeUu?.Code;
                    if (!string.IsNullOrWhiteSpace(code) && AutoCalculatedDeductionCodes.Contains(code))
                        continue;

                    var deductionAmount = empDed.Amount;

                    if (TryGetPercentageRateFromCode(empDed.DeductionTypeUu?.Code, out var percentage))
                    {
                        deductionAmount = RoundMoney(gross * (percentage / 100m));
                    }

                    AddPreviewDeductionWithCap(
                        deductions,
                        empDed.DeductionTypeUu?.Name ?? "Deducción",
                        deductionAmount,
                        gross,
                        ref totalDeductions);
                }
            }

            var netPay = Math.Max(gross - totalDeductions, 0m);

            return new PayslipPreviewDTO
            {
                EmployeeUuid = employee.Uuid,
                EmployeeName = $"{employee.PersonUu.FirstName} {employee.PersonUu.LastName}",
                EmployeeEmail = employee.PersonUu.Email,
                DepartmentName = employee.DepartmentUu?.Name ?? "Sin departamento",
                GrossEarnings = gross,
                TotalDeductions = totalDeductions,
                NetPay = netPay,
                ValidChildrenCount = employee.PersonUu.ValidChildrenCount ?? 0,
                HasSpouseCredit = employee.PersonUu.SpouseCredit == true,
                ChildrenCreditAmount = (employee.PersonUu.ValidChildrenCount ?? 0) * _options.IncomeTax.FamilyCredits.PerChildCredit,
                SpouseCreditAmount = employee.PersonUu.SpouseCredit == true ? _options.IncomeTax.FamilyCredits.SpouseCredit : 0m,
                Earnings = earnings,
                Deductions = deductions
            };
        }

        private void AddPreviewDeductionWithCap(
        List<DeductionLineDTO> deductions,
        string typeName,
        decimal proposedAmount,
        decimal gross,
        ref decimal totalDeductions)
        {
            if (gross <= 0 || proposedAmount <= 0)
                return;

            var remaining = gross - totalDeductions;
            if (remaining <= 0)
                return;

            var amount = Math.Min(proposedAmount, remaining);
            if (amount <= 0)
                return;

            totalDeductions += amount;
            deductions.Add(new DeductionLineDTO
            {
                TypeName = typeName,
                Amount = amount
            });
        }

        private Task<decimal> CapPersistedDeductionsToGrossAsync(Guid payslipUuid, decimal gross, decimal totalDeductions)
        {
            if (gross <= 0)
            {
                var allDeductions = _db.ChangeTracker.Entries<PayslipDeduction>()
                    .Where(e => e.Entity.PayslipUuid == payslipUuid && e.State != EntityState.Deleted)
                    .Select(e => e.Entity)
                    .ToList();

                foreach (var deduction in allDeductions)
                {
                    _db.PayslipDeductions.Remove(deduction);
                }

                return Task.FromResult(0m);
            }

            if (totalDeductions <= gross)
                return Task.FromResult(totalDeductions);

            var excess = totalDeductions - gross;

            var trackedDeductions = _db.ChangeTracker.Entries<PayslipDeduction>()
                .Where(e => e.Entity.PayslipUuid == payslipUuid && e.State != EntityState.Deleted)
                .Select(e => e.Entity)
                .OrderByDescending(d => d.Amount)
                .ToList();

            foreach (var deduction in trackedDeductions)
            {
                if (excess <= 0)
                    break;

                var reducible = Math.Min(deduction.Amount, excess);
                deduction.Amount -= reducible;
                excess -= reducible;

                if (deduction.Amount <= 0)
                {
                    _db.PayslipDeductions.Remove(deduction);
                }
            }

            return Task.FromResult(gross);
        }
    }
}
