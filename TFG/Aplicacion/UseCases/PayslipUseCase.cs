using Aplicacion.DTOs.Payrolls;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.UseCases
{
    public class PayslipUseCase
    {
        private readonly TFGContext _db;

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
                        Amount = d.Amount
                    }).ToList()
                })
                .FirstOrDefaultAsync();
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
    }
}
