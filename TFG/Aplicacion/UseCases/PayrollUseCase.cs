using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.UseCases
{
    public class PayrollUseCase
    {
        private readonly TFGContext _db;

        public PayrollUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<bool> ExecutePayroll(Guid payrollPeriodUuid)
        {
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
                    e.DeletedAt == null)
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
                    c.Status == EntitiesStatus.Active &&
                    c.DeletedAt == null)
                .OrderByDescending(c => c.StartDate)
                .FirstOrDefaultAsync();

            if (contract != null)
            {
                gross += contract.BaseSalary;

                _db.PayslipEarnings.Add(new PayslipEarning
                {
                    Uuid = Guid.CreateVersion7(),
                    PayslipUuid = payslip.Uuid,
                    EarningTypeUuid = await GetBaseSalaryEarningType(),
                    Units = 1,
                    Rate = contract.BaseSalary,
                    Amount = contract.BaseSalary
                });
            }

            var overtimeEntries = await _db.OvertimeEntries
                .Where(o =>
                    o.OvertimeRequestUu.EmployeeUuid == employee.Uuid &&
                    o.WorkDate >= period.StartDate &&
                    o.WorkDate <= period.EndDate)
                .ToListAsync();

            foreach (var overtime in overtimeEntries)
            {
                var hourlyRate = contract!.BaseSalary / 240m;
                var multiplier = GetOvertimeMultiplier(overtime.RateType);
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

            deductions += await ApplyStatutoryDeductions(
                payslip.Uuid,
                gross
            );

            deductions += await ApplyEmployeeDeductions(
                payslip.Uuid,
                employee.Uuid,
                period
            );

            payslip.GrossEarnings = gross;
            payslip.TotalDeductions = deductions;
        }


        private static readonly Dictionary<string, decimal> StatutoryRates = new()
        {
            { "CCSS_SEM", 0.055m },   // Seguro Enfermedad y Maternidad
            { "CCSS_IVM", 0.0417m }   // Invalidez, Vejez y Muerte
        };

        private async Task<decimal> ApplyStatutoryDeductions(Guid payslipUuid, decimal gross)
        {
            decimal total = 0;

            var deductionTypes = await _db.DeductionTypes
                .Where(d =>
                    d.Scope == "EMPLOYEE" &&
                    d.DeletedAt == null)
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

            return total;
        }


        private async Task<decimal> ApplyEmployeeDeductions(Guid payslipUuid, Guid employeeUuid, PayrollPeriod period)
        {
            decimal total = 0;

            var deductions = await _db.EmployeeDeductions
                .Where(ed =>
                    ed.EmployeeUuid == employeeUuid &&
                    ed.Status == EntitiesStatus.Active &&
                    ed.DeletedAt == null &&
                    ed.StartDate <= period.EndDate &&
                    (ed.EndDate == null || ed.EndDate >= period.StartDate))
                .ToListAsync();

            foreach (var deduction in deductions)
            {
                total += deduction.Amount;

                _db.PayslipDeductions.Add(new PayslipDeduction
                {
                    Uuid = Guid.CreateVersion7(),
                    PayslipUuid = payslipUuid,
                    DeductionTypeUuid = deduction.DeductionTypeUuid,
                    Amount = deduction.Amount
                });
            }

            return total;
        }

        #region Helpers

        private static decimal GetOvertimeMultiplier(string rateType)
        {
            return rateType switch
            {
                "OVERTIME_1_5" => 1.5m,
                "OVERTIME_2_0" => 2.0m,
                "OVERTIME_3_0" => 3.0m,
                _ => 1.5m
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

        #endregion
    }
}
