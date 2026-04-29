using Aplicacion.DTOs.Payrolls;
using Aplicacion.Options;
using Aplicacion.Services;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Aplicacion.UseCases
{
    public class PayslipUseCase
    {
        private readonly TFGContext _db;
        private readonly IPayrollRuntimeSettingsService _runtimeSettingsService;
        private PayrollCROptions _options = new();

        private static readonly Dictionary<string, decimal> StatutoryRates = new()
        {
            { "CCSS_SEM", 0.055m },
            { "CCSS_IVM", 0.0417m }
        };

        public PayslipUseCase(TFGContext db, IPayrollRuntimeSettingsService runtimeSettingsService)
        {
            _db = db;
            _runtimeSettingsService = runtimeSettingsService;
        }

        public async Task<List<Payslip>> GetByEmployee(Guid employeeUuid)
        {
            return await _db.Payslips
                .AsNoTracking()
                .Where(p => p.EmployeeUuid == employeeUuid)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<PayslipListItemDTO>> GetMine(Guid employeeUuid)
        {
            return await _db.Payslips
                .AsNoTracking()
                .Where(p => p.EmployeeUuid == employeeUuid)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PayslipListItemDTO
                {
                    Uuid = p.Uuid,
                    CreatedAt = p.CreatedAt,
                    GrossEarnings = p.GrossEarnings,
                    TotalDeductions = p.TotalDeductions
                })
                .ToListAsync();
        }

        public async Task<List<PayslipListItemDTO>> GetAllForAdmin(Guid? employeeUuidFilter = null, int? periodNoFilter = null)
        {
            var query = _db.Payslips
                .AsNoTracking()
                .Include(p => p.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Include(p => p.PayrollRunUu)
                    .ThenInclude(r => r.PeriodUu)
                .AsQueryable();

            if (employeeUuidFilter.HasValue)
            {
                query = query.Where(p => p.EmployeeUuid == employeeUuidFilter.Value);
            }

            if (periodNoFilter.HasValue)
            {
                query = query.Where(p => p.PayrollRunUu != null && p.PayrollRunUu.PeriodUu.PeriodNo == periodNoFilter.Value);
            }

            return await query
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PayslipListItemDTO
                {
                    Uuid = p.Uuid,
                    CreatedAt = p.CreatedAt,
                    GrossEarnings = p.GrossEarnings,
                    TotalDeductions = p.TotalDeductions,
                    EmployeeName = p.EmployeeUu.PersonUu.FirstName + " " + p.EmployeeUu.PersonUu.LastName,
                    EmployeeIdentification = p.EmployeeUu.PersonUu.NationalId,
                    PeriodNo = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.PeriodNo : 0,
                    PeriodStartDate = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.StartDate : null,
                    PeriodEndDate = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.EndDate : null
                })
                .ToListAsync();
        }

        public async Task<PayslipDetailDTO?> GetDetailForAdmin(Guid payslipUuid)
        {
            var detail = await _db.Payslips
                .AsNoTracking()
                .Where(p => p.Uuid == payslipUuid)
                .Select(p => new PayslipDetailDTO
                {
                    Uuid = p.Uuid,
                    CreatedAt = p.CreatedAt,
                    GrossEarnings = p.GrossEarnings,
                    TotalDeductions = p.TotalDeductions,
                    EmployeeName = $"{p.EmployeeUu.PersonUu.FirstName} {p.EmployeeUu.PersonUu.LastName}",
                    EmployeeEmail = p.EmployeeUu.PersonUu.Email,
                    EmployeeIdentification = p.EmployeeUu.PersonUu.NationalId,
                    DepartmentName = p.EmployeeUu.DepartmentUu != null ? p.EmployeeUu.DepartmentUu.Name : "N/A",
                    JobPositionName = p.EmployeeUu.JobPositionUu != null ? p.EmployeeUu.JobPositionUu.Name : "N/A",
                    PeriodNo = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.PeriodNo : 0,
                    PeriodStartDate = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.StartDate : null,
                    PeriodEndDate = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.EndDate : null,
                    PayDate = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.PayDate : null,
                    ContractBaseSalary = p.EmployeeUu.EmploymentContracts
                        .Where(c => c.Status == EntitiesStatus.Active && c.DeletedAt == null)
                        .Select(c => c.BaseSalary)
                        .FirstOrDefault(),
                    HourlyRate = p.EmployeeUu.EmploymentContracts
                        .Where(c => c.Status == EntitiesStatus.Active && c.DeletedAt == null)
                        .Select(c => c.BaseSalary / (c.WorkScheduleUu.WeeklyHours * 52m / 12m))
                        .FirstOrDefault(),
                    RegularHoursWorked = p.PayslipEarnings
                        .Where(e => e.EarningTypeUu.Code == "BASE")
                        .Select(e => e.Units)
                        .FirstOrDefault(),
                    ValidChildrenCount = p.EmployeeUu.PersonUu.ValidChildrenCount ?? 0,
                    HasSpouseCredit = p.EmployeeUu.PersonUu.SpouseCredit == true,
                    Earnings = p.PayslipEarnings.Select(e => new PayslipEarningItemDTO
                    {
                        TypeName = e.EarningTypeUu.Name,
                        TypeCode = e.EarningTypeUu.Code,
                        Units = e.Units,
                        Rate = e.Rate,
                        Amount = e.Amount
                    }).ToList(),
                    Deductions = p.PayslipDeductions.Select(d => new PayslipDeductionItemDTO
                    {
                        TypeName = d.DeductionTypeUu.Name,
                        TypeCode = d.DeductionTypeUu.Code,
                        Amount = d.Amount,
                        PercentageRate = ExtractPercentageFromCode(d.DeductionTypeUu.Code)
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            NormalizePayslipDeductions(detail);
            if (detail is not null)
                await ApplyFamilyCreditsAsync(detail, payslipUuid);
            return detail;
        }

        public async Task<Payslip?> GetByUuid(Guid uuid)
        {
            return await _db.Payslips
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Uuid == uuid);
        }

        public async Task<Payslip?> GetDetail(Guid uuid)
        {
            return await _db.Payslips
                .AsNoTracking()
                .Include(p => p.PayslipEarnings)
                .Include(p => p.PayslipDeductions)
                .FirstOrDefaultAsync(p => p.Uuid == uuid);
        }

        public async Task<PayslipDetailDTO?> GetMineDetail(Guid employeeUuid, Guid payslipUuid)
        {
            var detail = await _db.Payslips
                .AsNoTracking()
                .Where(p => p.EmployeeUuid == employeeUuid && p.Uuid == payslipUuid)
                .Select(p => new PayslipDetailDTO
                {
                    Uuid = p.Uuid,
                    CreatedAt = p.CreatedAt,
                    GrossEarnings = p.GrossEarnings,
                    TotalDeductions = p.TotalDeductions,
                    EmployeeName = $"{p.EmployeeUu.PersonUu.FirstName} {p.EmployeeUu.PersonUu.LastName}",
                    EmployeeEmail = p.EmployeeUu.PersonUu.Email,
                    EmployeeIdentification = p.EmployeeUu.PersonUu.NationalId,
                    DepartmentName = p.EmployeeUu.DepartmentUu != null ? p.EmployeeUu.DepartmentUu.Name : "N/A",
                    JobPositionName = p.EmployeeUu.JobPositionUu != null ? p.EmployeeUu.JobPositionUu.Name : "N/A",
                    PeriodNo = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.PeriodNo : 0,
                    PeriodStartDate = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.StartDate : null,
                    PeriodEndDate = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.EndDate : null,
                    PayDate = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.PayDate : null,
                    ContractBaseSalary = p.EmployeeUu.EmploymentContracts
                        .Where(c => c.Status == EntitiesStatus.Active && c.DeletedAt == null)
                        .Select(c => c.BaseSalary)
                        .FirstOrDefault(),
                    HourlyRate = p.EmployeeUu.EmploymentContracts
                        .Where(c => c.Status == EntitiesStatus.Active && c.DeletedAt == null)
                        .Select(c => c.BaseSalary / (c.WorkScheduleUu.WeeklyHours * 52m / 12m))
                        .FirstOrDefault(),
                    RegularHoursWorked = p.PayslipEarnings
                        .Where(e => e.EarningTypeUu.Code == "BASE")
                        .Select(e => e.Units)
                        .FirstOrDefault(),
                    ValidChildrenCount = p.EmployeeUu.PersonUu.ValidChildrenCount ?? 0,
                    HasSpouseCredit = p.EmployeeUu.PersonUu.SpouseCredit == true,
                    Earnings = p.PayslipEarnings.Select(e => new PayslipEarningItemDTO
                    {
                        TypeName = e.EarningTypeUu.Name,
                        TypeCode = e.EarningTypeUu.Code,
                        Units = e.Units,
                        Rate = e.Rate,
                        Amount = e.Amount
                    }).ToList(),
                    Deductions = p.PayslipDeductions.Select(d => new PayslipDeductionItemDTO
                    {
                        TypeName = d.DeductionTypeUu.Name,
                        TypeCode = d.DeductionTypeUu.Code,
                        Amount = d.Amount,
                        PercentageRate = ExtractPercentageFromCode(d.DeductionTypeUu.Code)
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            NormalizePayslipDeductions(detail);
            if (detail is not null)
                await ApplyFamilyCreditsAsync(detail, payslipUuid);
            return detail;
        }

        public async Task<bool> AddManualBonusAsync(Guid payslipUuid, decimal amount, decimal units = 1m)
        {
            if (amount < 1_000m)
                throw new ArgumentException("El monto del bono debe ser mayor o igual a 1,000.");

            if (amount > 4_000_000m)
                throw new ArgumentException("El monto del bono no puede ser mayor a 4,000,000.");

            if (amount % 500m != 0)
                throw new ArgumentException("El monto del bono debe aplicarse en incrementos de 500.");

            if (units <= 0)
                throw new ArgumentException("Las unidades del bono deben ser mayores a 0.");

            var payslip = await _db.Payslips
                .Include(p => p.PayrollRunUu)
                    .ThenInclude(r => r.PeriodUu)
                .FirstOrDefaultAsync(p => p.Uuid == payslipUuid && p.DeletedAt == null);

            if (payslip is null || payslip.PayrollRunUu?.PeriodUu is null)
                return false;

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (payslip.PayrollRunUu.PeriodUu.EndDate < today)
                throw new ArgumentException("La planilla de ese período ya cerró. El bono debe aplicarse al siguiente período.");

            var bonusEarningTypeUuid = await GetOrCreateBonusEarningTypeAsync();

            _db.PayslipEarnings.Add(new PayslipEarning
            {
                Uuid = Guid.CreateVersion7(),
                PayslipUuid = payslipUuid,
                EarningTypeUuid = bonusEarningTypeUuid,
                Units = units,
                Rate = amount,
                Amount = Math.Round(amount * units, 2)
            });

            await _db.SaveChangesAsync();

            await RecalculatePayslipTotalsAsync(payslip, payslip.PayrollRunUu.PeriodUu);
            return true;
        }

        public async Task<object?> Download(Guid uuid)
        {
            var payslip = await _db.Payslips
                .AsNoTracking()
                .Include(p => p.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Include(p => p.PayslipEarnings)
                .Include(p => p.PayslipDeductions)
                .FirstOrDefaultAsync(p => p.Uuid == uuid);

            if (payslip is null)
                return null;

            return new
            {
                Payslip = payslip,
                GeneratedAt = DateTime.UtcNow
            };
        }

        private async Task RecalculatePayslipTotalsAsync(Payslip payslip, PayrollPeriod period)
        {
            var gross = await _db.PayslipEarnings
                .Where(e => e.PayslipUuid == payslip.Uuid)
                .SumAsync(e => e.Amount);

            var deductions = await RebuildDeductionsAsync(payslip.Uuid, payslip.EmployeeUuid, period, gross);

            payslip.GrossEarnings = gross;
            payslip.TotalDeductions = deductions;
            payslip.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
        }

        private async Task<decimal> RebuildDeductionsAsync(Guid payslipUuid, Guid employeeUuid, PayrollPeriod period, decimal gross)
        {
            _options = await _runtimeSettingsService.GetAsync();

            await _db.PayslipDeductions
                .Where(d => d.PayslipUuid == payslipUuid)
                .ExecuteDeleteAsync();

            decimal total = 0;

            var semBase = await GetContributoryBase("CCSS_SEM", gross, employeeUuid, period);
            var ivmBase = await GetContributoryBase("CCSS_IVM", gross, employeeUuid, period);

            var ccssBpopTotal =
                RoundMoney(semBase * _options.SocialSecurity.EmployeeDeductionsRates.CcssSem) +
                RoundMoney(ivmBase * _options.SocialSecurity.EmployeeDeductionsRates.CcssIvm) +
                RoundMoney(gross * _options.SocialSecurity.EmployeeDeductionsRates.BancoPopularEmployee);

            if (ccssBpopTotal > 0)
            {
                total += ccssBpopTotal;

                _db.PayslipDeductions.Add(new PayslipDeduction
                {
                    Uuid = Guid.CreateVersion7(),
                    PayslipUuid = payslipUuid,
                    DeductionTypeUuid = await GetOrCreateDeductionType("CCSS_BPOP_TOTAL", "CCSS + Banco Popular (Trabajador)", "EMPLOYEE"),
                    Amount = ccssBpopTotal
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

            var employeeDeductions = await _db.EmployeeDeductions
                .Include(ed => ed.DeductionTypeUu)
                .Where(ed =>
                    ed.EmployeeUuid == employeeUuid &&
                    ed.Status == EntitiesStatus.Active &&
                    ed.DeletedAt == null &&
                    ed.StartDate <= period.EndDate &&
                    (ed.EndDate == null || ed.EndDate >= period.StartDate))
                .ToListAsync();

            foreach (var deduction in employeeDeductions)
            {
                if (deduction.DeductionTypeUu is not null)
                {
                    var code = deduction.DeductionTypeUu.Code;
                    if (code == "CCSS_SEM" || code == "CCSS_IVM" || code == "BANCO_POPULAR_EMP" || code == "CCSS_BPOP_TOTAL" || code == "RENTA")
                        continue;
                }

                var amount = deduction.Amount;

                if (TryGetPercentageRateFromCode(deduction.DeductionTypeUu?.Code, out var percentageRate))
                    amount = RoundMoney(gross * (percentageRate / 100m));

                total += amount;

                _db.PayslipDeductions.Add(new PayslipDeduction
                {
                    Uuid = Guid.CreateVersion7(),
                    PayslipUuid = payslipUuid,
                    DeductionTypeUuid = deduction.DeductionTypeUuid,
                    Amount = amount
                });
            }

            await _db.SaveChangesAsync();
            return total;
        }

        private async Task<Guid> GetOrCreateBonusEarningTypeAsync()
        {
            var existing = await _db.EarningTypes
                .Where(e => e.Code == "BONUS" && e.DeletedAt == null)
                .Select(e => (Guid?)e.Uuid)
                .FirstOrDefaultAsync();

            if (existing.HasValue)
                return existing.Value;

            var type = new EarningType
            {
                Uuid = Guid.CreateVersion7(),
                Code = "BONUS",
                Name = "BONO",
                CreatedAt = DateTime.UtcNow
            };

            _db.EarningTypes.Add(type);
            await _db.SaveChangesAsync();
            return type.Uuid;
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

        private decimal RoundMoney(decimal value)
            => Math.Round(value, 2, MidpointRounding.AwayFromZero);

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

            var previousPeriodUuids = monthPeriods.Take(currentIndex).Select(p => p.Uuid).ToList();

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
            return Math.Max(assignedNow, 0m);
        }

        private decimal CalculateMonthlyIncomeTax(decimal monthlyGross, int validChildrenCount, bool spouseCredit)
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

            var fc = _options.IncomeTax.FamilyCredits;
            decimal familyCredit = validChildrenCount * fc.PerChildCredit;
            if (spouseCredit)
                familyCredit += fc.SpouseCredit;

            tax -= familyCredit;

            return RoundMoney(Math.Max(tax, 0m));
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

        private static decimal? ExtractPercentageFromCode(string? deductionCode)
        {
            if (TryGetPercentageRateFromCode(deductionCode, out var percentage))
            {
                return percentage;
            }
            return null;
        }

        private DateTime GetPeriodCutoff(PayrollPeriod period)
        {
            var payDateStart = DateTime.SpecifyKind(period.PayDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            return payDateStart.AddHours(-_options.Cutoffs.OvertimeApprovalHoursBeforePayDate);
        }

        private static void NormalizePayslipDeductions(PayslipDetailDTO? detail)
        {
            if (detail?.Deductions is null || detail.Deductions.Count == 0)
                return;

            detail.Deductions = detail.Deductions
                .GroupBy(d => new { d.TypeCode, d.TypeName, d.PercentageRate })
                .Select(g => new PayslipDeductionItemDTO
                {
                    TypeCode = g.Key.TypeCode,
                    TypeName = g.Key.TypeName,
                    PercentageRate = g.Key.PercentageRate,
                    Amount = g.Sum(x => x.Amount)
                })
                .Where(d => !(string.Equals(d.TypeCode, "RENTA", StringComparison.OrdinalIgnoreCase) && d.Amount <= 1m))
                .OrderByDescending(d => d.Amount)
                .ToList();
        }

        private async Task ApplyFamilyCreditsAsync(PayslipDetailDTO? detail, Guid payslipUuid)
        {
            if (detail is null) return;

            var hasRenta = detail.Deductions.Any(d =>
                string.Equals(d.TypeCode, "RENTA", StringComparison.OrdinalIgnoreCase) && d.Amount > 0);

            if (!hasRenta) return;

            // Obtener cantidad de períodos en el mes para prorratear los créditos
            var periodsInMonth = await GetPeriodsInMonthForPayslip(payslipUuid);
            detail.PeriodsInMonth = periodsInMonth;

            var fc = _options.IncomeTax.FamilyCredits;
            detail.ChildrenCreditAmount = Math.Round(detail.ValidChildrenCount * fc.PerChildCredit / periodsInMonth, 2);
            detail.SpouseCreditAmount = detail.HasSpouseCredit ? Math.Round(fc.SpouseCredit / periodsInMonth, 2) : 0m;
        }

        private async Task<int> GetPeriodsInMonthForPayslip(Guid payslipUuid)
        {
            var periodInfo = await _db.Payslips
                .AsNoTracking()
                .Where(p => p.Uuid == payslipUuid)
                .Select(p => new
                {
                    p.PayrollRunUu!.PeriodUu!.StartDate,
                    p.PayrollRunUu!.PeriodUu!.CalendarUuid
                })
                .FirstOrDefaultAsync();

            if (periodInfo is null)
                return 1;

            var monthStart = new DateOnly(periodInfo.StartDate.Year, periodInfo.StartDate.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var count = await _db.PayrollPeriods
                .AsNoTracking()
                .CountAsync(p =>
                    p.CalendarUuid == periodInfo.CalendarUuid &&
                    p.DeletedAt == null &&
                    p.StartDate <= monthEnd &&
                    p.EndDate >= monthStart);

            return Math.Max(count, 1);
        }
    }
}
