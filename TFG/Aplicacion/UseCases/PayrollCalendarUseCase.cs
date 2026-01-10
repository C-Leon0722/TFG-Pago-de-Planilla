
using Aplicacion.DTOs.Payrolls;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class PayrollCalendarUseCase
    {
        private readonly TFGContext _db;

        public PayrollCalendarUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<PayrollCalendar>> GetByCompany(Guid companyUuid)
        {
            return await _db.PayrollCalendars
                .AsNoTracking()
                .Where(pc => pc.CompanyUuid == companyUuid && pc.DeletedAt == null)
                .OrderBy(pc => pc.Frequency)
                .ToListAsync();
        }

        public async Task<PayrollCalendar?> GetByUuid(Guid uuid)
        {
            return await _db.PayrollCalendars
                .AsNoTracking()
                .FirstOrDefaultAsync(pc => pc.Uuid == uuid && pc.DeletedAt == null);
        }

        public async Task<PayrollCalendar> Create(UpsertPayrollCalendarDTO dto)
        {
            Validate(dto);

            var entity = new PayrollCalendar
            {
                Uuid = Guid.CreateVersion7(),
                CompanyUuid = dto.CompanyUuid,
                Frequency = dto.Frequency,
                CutoffDay = dto.CutoffDay,
                PayDay = dto.PayDay,
                AguinaldoStartMonth = dto.AguinaldoStartMonth,
                AguinaldoStartDay = dto.AguinaldoStartDay,
                AguinaldoEndMonth = dto.AguinaldoEndMonth,
                AguinaldoEndDay = dto.AguinaldoEndDay,
                CreatedAt = DateTime.UtcNow
            };

            _db.PayrollCalendars.Add(entity);
            await _db.SaveChangesAsync();

            return entity;
        }
        public async Task<bool> Update(Guid uuid, UpsertPayrollCalendarDTO dto)
        {
            Validate(dto);

            var affected = await _db.PayrollCalendars
                .Where(pc => pc.Uuid == uuid && pc.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Frequency, dto.Frequency)
                    .SetProperty(p => p.CutoffDay, dto.CutoffDay)
                    .SetProperty(p => p.PayDay, dto.PayDay)
                    .SetProperty(p => p.AguinaldoStartMonth, dto.AguinaldoStartMonth)
                    .SetProperty(p => p.AguinaldoStartDay, dto.AguinaldoStartDay)
                    .SetProperty(p => p.AguinaldoEndMonth, dto.AguinaldoEndMonth)
                    .SetProperty(p => p.AguinaldoEndDay, dto.AguinaldoEndDay)
                    .SetProperty(p => p.UpdatedAt, DateTime.UtcNow)
                );

            return affected == 1;
        }

        public async Task<bool> Delete(Guid uuid, ClaimsPrincipal principal)
        {
            var affected = await _db.PayrollCalendars
                .Where(pc => pc.Uuid == uuid && pc.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.DeletedAt, DateTime.UtcNow)
                    .SetProperty(p => p.DeletedBy, principal.GetPersonId().ToString())
                );

            return affected == 1;
        }

        private static void Validate(UpsertPayrollCalendarDTO dto)
        {
            if (dto.CutoffDay is < 1 or > 31)
                throw new ArgumentException("CutoffDay inválido");

            if (dto.PayDay is < 1 or > 31)
                throw new ArgumentException("PayDay inválido");
        }
    }
}
