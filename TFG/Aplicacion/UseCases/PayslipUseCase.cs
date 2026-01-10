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
