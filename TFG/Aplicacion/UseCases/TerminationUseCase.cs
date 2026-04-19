using Aplicacion.DTOs.Employee;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.UseCases
{
    public class TerminationUseCase
    {
        private readonly TFGContext _db;
        private static readonly TimeZoneInfo BusinessTimeZone = ResolveBusinessTimeZone();

        public TerminationUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<Termination> TerminateEmployee(CreateTerminationDTO dto)
        {
            var employee = await _db.Employees
                .Include(e => e.EmploymentContracts)
                .FirstOrDefaultAsync(e =>
                    e.Uuid == dto.EmployeeUuid &&
                    e.Status == EntitiesStatus.Active &&
                    e.DeletedAt == null);

            if (employee is null)
                throw new InvalidOperationException("Empleado no válido");

            ValidateTerminationDate(dto.TerminationDate);

            if (dto.TerminationDate < employee.HireDate)
                throw new InvalidOperationException("La fecha de liquidación no puede ser menor a la fecha de contratación.");

            var contract = employee.EmploymentContracts
                .Where(c => c.Status == EntitiesStatus.Active)
                .OrderByDescending(c => c.StartDate)
                .FirstOrDefault();

            if (contract is null)
                throw new InvalidOperationException("El empleado no tiene contrato activo");

            var calculation = await CalculateTermination(dto);

            var termination = new Termination
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = employee.Uuid,
                TerminationDate = dto.TerminationDate,
                Reason = dto.Reason,
                NoticePaid = calculation.NoticePaid,
                UnusedVacationPaid = calculation.UnusedVacationPaid,
                SeverancePaid = calculation.SeverancePaid,
                CreatedAt = DateTime.UtcNow
            };

            _db.Terminations.Add(termination);

            employee.Status = EntitiesStatus.Inactive;
            employee.UpdatedAt = DateTime.UtcNow;

            foreach (var c in employee.EmploymentContracts)
            {
                c.Status = EntitiesStatus.Inactive;
                c.UpdatedAt = DateTime.UtcNow;
            }

            var account = await _db.Accounts
                .FirstOrDefaultAsync(a => a.EmployeeUuid == employee.Uuid);

            if (account != null)
            {
                account.Status = EntitiesStatus.Inactive;
                account.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();

            return termination;
        }

        public async Task<TerminationCalculationDTO> CalculateTermination(CreateTerminationDTO dto)
        {
            var employee = await _db.Employees
                .AsNoTracking()
                .Include(e => e.EmploymentContracts)
                .FirstOrDefaultAsync(e =>
                    e.Uuid == dto.EmployeeUuid &&
                    e.Status == EntitiesStatus.Active &&
                    e.DeletedAt == null);

            if (employee is null)
                throw new InvalidOperationException("Empleado no válido");

            ValidateTerminationDate(dto.TerminationDate);

            if (dto.TerminationDate < employee.HireDate)
                throw new InvalidOperationException("La fecha de liquidación no puede ser menor a la fecha de contratación.");

            var contract = employee.EmploymentContracts
                .Where(c => c.Status == EntitiesStatus.Active)
                .OrderByDescending(c => c.StartDate)
                .FirstOrDefault();

            if (contract is null)
                throw new InvalidOperationException("El empleado no tiene contrato activo");

            var dailySalary = await GetAverageDailySalary(employee.Uuid, dto.TerminationDate);

            var unusedVacation = CalculateUnusedVacation(employee.HireDate, dto.TerminationDate, dailySalary);
            var noticePaid = dto.PayNotice
                ? CalculatePreaviso(employee.HireDate, dto.TerminationDate, dailySalary)
                : 0;

            var severancePaid = dto.IsWithEmployerLiability
                ? CalculateCesantia(employee.HireDate, dto.TerminationDate, dailySalary)
                : 0;

            var proportionalBonus = await CalculateProportionalBonus(employee.Uuid, dto.TerminationDate);

            var retirementFund = CalculateRetirementFund(employee.HireDate, dto.TerminationDate, dailySalary);

            return new TerminationCalculationDTO
            {
                EmployeeUuid = employee.Uuid,
                TerminationDate = dto.TerminationDate,
                Reason = dto.Reason,
                NoticePaid = noticePaid,
                UnusedVacationPaid = unusedVacation,
                SeverancePaid = severancePaid,
                ProportionalBonusPaid = proportionalBonus,
                RetirementFundPaid = retirementFund,
                TotalSettlement = noticePaid + unusedVacation + severancePaid + proportionalBonus + retirementFund
            };
        }

        public async Task<Termination?> GetByEmployee(Guid employeeUuid)
        {
            return await _db.Terminations
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.EmployeeUuid == employeeUuid);
        }

        public async Task<List<TerminationListItemDTO>> GetByCompany(Guid companyUuid)
        {
            var items = await _db.Terminations
                .AsNoTracking()
                .Include(t => t.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Where(t => t.EmployeeUu.CompanyUuid == companyUuid)
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new TerminationListItemDTO
                {
                    Uuid = t.Uuid,
                    EmployeeUuid = t.EmployeeUuid,
                    EmployeeName = $"{t.EmployeeUu.PersonUu.FirstName} {t.EmployeeUu.PersonUu.LastName}",
                    TerminationDate = t.TerminationDate,
                    Reason = t.Reason,
                    NoticePaid = t.NoticePaid,
                    UnusedVacationPaid = t.UnusedVacationPaid,
                    SeverancePaid = t.SeverancePaid,
                    CreatedAt = t.CreatedAt
                })
                .ToListAsync();

            foreach (var item in items)
            {
                item.ProportionalBonusPaid = await CalculateProportionalBonus(item.EmployeeUuid, item.TerminationDate);
                item.TotalSettlement = item.NoticePaid + item.UnusedVacationPaid + item.SeverancePaid + item.ProportionalBonusPaid;
            }

            return items;
        }

        public async Task<decimal> CalculateProportionalBonus(Guid employeeUuid, DateOnly terminationDate)
        {
            var periodStart = GetAguinaldoPeriodStart(terminationDate);

            var totalBase = await _db.Payslips
                .AsNoTracking()
                .Where(p => p.EmployeeUuid == employeeUuid)
                .Where(p => p.CreatedAt >= periodStart.ToDateTime(TimeOnly.MinValue) && p.CreatedAt <= terminationDate.ToDateTime(TimeOnly.MaxValue))
                .SumAsync(p => (decimal?)p.GrossEarnings) ?? 0m;

            return Math.Round(totalBase / 12m, 2, MidpointRounding.AwayFromZero);
        }

        #region Helpers

        private static DateOnly GetAguinaldoPeriodStart(DateOnly date)
            => date.Month == 12 ? new DateOnly(date.Year, 12, 1) : new DateOnly(date.Year - 1, 12, 1);

        private static (int years, int months) GetServiceTime(DateOnly start, DateOnly end)
        {
            int years = end.Year - start.Year;
            int months = end.Month - start.Month;

            if (end.Day < start.Day)
                months--;

            if (months < 0)
            {
                years--;
                months += 12;
            }

            return (years, months);
        }

        private decimal CalculatePreaviso(DateOnly start, DateOnly end, decimal dailySalary)
        {
            var (years, months) = GetServiceTime(start, end);

            if (years == 0 && months < 3)
                return 0;

            if (years == 0 && months < 6)
                return dailySalary * 7;

            if (years == 0)
                return dailySalary * 15;

            return dailySalary * 30;
        }

        private decimal CalculateCesantia(DateOnly start, DateOnly end, decimal dailySalary)
        {
            var (years, months) = GetServiceTime(start, end);

            if (years == 0 && months < 3)
                return 0;

            if (years == 0 && months < 6)
                return dailySalary * 7;

            if (years == 0)
                return dailySalary * 14;

            int cappedYears = Math.Min(years, 8);
            decimal totalDays = 0;

            for (int i = 1; i <= cappedYears; i++)
            {
                totalDays += i switch
                {
                    1 => 19.5m,
                    2 => 20m,
                    3 => 20.5m,
                    4 => 21m,
                    5 => 21.24m,
                    6 => 21.5m,
                    _ => 22m
                };
            }

            if (months >= 6 && cappedYears < 8)
            {
                totalDays += cappedYears switch
                {
                    1 => 20m,
                    2 => 20.5m,
                    3 => 21m,
                    4 => 21.24m,
                    5 => 21.5m,
                    _ => 22m
                };
            }

            return totalDays * dailySalary;
        }

        private decimal CalculateUnusedVacation(DateOnly start, DateOnly end, decimal dailySalary)
        {
            var totalDaysWorked = end.DayNumber - start.DayNumber;
            var totalMonths = (end.Year - start.Year) * 12 + (end.Month - start.Month);

            decimal vacationDays = totalDaysWorked < 350
                ? totalMonths * 1.0m
                : totalMonths * 1.25m;

            return vacationDays * dailySalary;
        }

        /// <summary>
        /// Calcula el Fondo de Capitalización Laboral (FCL / jubilación).
        /// El patrono aporta 3% del salario mensual. Se calcula proporcionalmente
        /// según los meses trabajados.
        /// </summary>
        private static decimal CalculateRetirementFund(DateOnly start, DateOnly end, decimal dailySalary)
        {
            var monthlySalary = dailySalary * 30m;
            var totalMonths = (end.Year - start.Year) * 12 + (end.Month - start.Month);
            if (totalMonths <= 0) return 0;

            return Math.Round(monthlySalary * 0.03m * totalMonths, 2, MidpointRounding.AwayFromZero);
        }

        private async Task<decimal> GetAverageDailySalary(Guid employeeUuid, DateOnly referenceDate)
        {
            var lastSixMonths = referenceDate.AddMonths(-6);

            var salaries = await _db.Payslips
                .Where(p => p.EmployeeUuid == employeeUuid && p.CreatedAt >= lastSixMonths.ToDateTime(TimeOnly.MinValue) && p.CreatedAt <= referenceDate.ToDateTime(TimeOnly.MaxValue))
                .Select(p => p.GrossEarnings)
                .ToListAsync();

            if (salaries.Any())
                return salaries.Average() / 30m;

            var baseSalary = await _db.EmploymentContracts
                .Where(c => c.EmployeeUuid == employeeUuid)
                .OrderByDescending(c => c.StartDate)
                .Select(c => c.BaseSalary)
                .FirstAsync();

            return baseSalary / 30m;
        }

        private static void ValidateTerminationDate(DateOnly terminationDate)
        {
            var businessToday = GetBusinessToday();
            var businessYesterday = businessToday.AddDays(-1);

            if (terminationDate != businessToday && terminationDate != businessYesterday)
            {
                throw new InvalidOperationException("La fecha de liquidación permitida es únicamente hoy o ayer (hora Costa Rica).");
            }
        }

        private static DateOnly GetBusinessToday() => DateOnly.FromDateTime(ToBusinessLocalTime(DateTime.UtcNow));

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

        #endregion
    }
}
