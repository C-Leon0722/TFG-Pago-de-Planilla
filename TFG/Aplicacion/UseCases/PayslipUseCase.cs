using Aplicacion.DTOs.Payrolls;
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

        private static readonly Dictionary<string, decimal> StatutoryRates = new()
        {
            { "CCSS_SEM", 0.055m },
            { "CCSS_IVM", 0.0417m }
        };

        public PayslipUseCase(TFGContext db)
        {
            _db = db;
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
            return await _db.Payslips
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
                    PeriodNo = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.PeriodNo : 0,
                    PeriodStartDate = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.StartDate : null,
                    PeriodEndDate = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.EndDate : null,
                    PayDate = p.PayrollRunUu != null ? p.PayrollRunUu.PeriodUu.PayDate : null,
                    Earnings = p.PayslipEarnings.Select(e => new PayslipEarningItemDTO
                    {
                        TypeName = e.EarningTypeUu.Name,
                        Units = e.Units,
                        Rate = e.Rate,
                        Amount = e.Amount
                    }).ToList(),
                    Deductions = p.PayslipDeductions.Select(d => new PayslipDeductionItemDTO
                    {
                        TypeName = d.DeductionTypeUu.Name,
                        TypeCode = d.DeductionTypeUu.Code,
                        Amount = d.Amount
                    }).ToList()
                })
                .FirstOrDefaultAsync();
        }

        public async Task<bool> AddManualBonusAsync(Guid payslipUuid, decimal amount, decimal units = 1m)
        {
            if (amount <= 0)
                throw new ArgumentException("El monto del bono debe ser mayor a 0.");

            if (units <= 0)
                throw new ArgumentException("Las unidades del bono deben ser mayores a 0.");

            var payslip = await _db.Payslips
                .Include(p => p.PayrollRunUu)
                    .ThenInclude(r => r.PeriodUu)
                .FirstOrDefaultAsync(p => p.Uuid == payslipUuid && p.DeletedAt == null);

            if (payslip is null || payslip.PayrollRunUu?.PeriodUu is null)
                return false;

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
            await _db.PayslipDeductions
                .Where(d => d.PayslipUuid == payslipUuid)
                .ExecuteDeleteAsync();

            decimal total = 0;

            var deductionTypes = await _db.DeductionTypes
                .Where(d => d.Scope == "EMPLOYEE" && d.DeletedAt == null)
                .ToListAsync();

            foreach (var type in deductionTypes)
            {
                if (!StatutoryRates.TryGetValue(type.Code, out var rate))
                    continue;

                var amount = Math.Round(gross * rate, 2);
                total += amount;

                _db.PayslipDeductions.Add(new PayslipDeduction
                {
                    Uuid = Guid.CreateVersion7(),
                    PayslipUuid = payslipUuid,
                    DeductionTypeUuid = type.Uuid,
                    Amount = amount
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
                var amount = deduction.Amount;

                if (TryGetPercentageRateFromCode(deduction.DeductionTypeUu?.Code, out var percentageRate))
                {
                    amount = Math.Round(gross * (percentageRate / 100m), 2);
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
    }
}
