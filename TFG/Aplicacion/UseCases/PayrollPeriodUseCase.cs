using Aplicacion.DTOs.Payrolls;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class PayrollPeriodUseCase
    {
        private readonly TFGContext _db;

        public PayrollPeriodUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<PayrollPeriod>> GetByCalendar(Guid calendarUuid)
        {
            return await _db.PayrollPeriods
                .AsNoTracking()
                .Where(pp => pp.CalendarUuid == calendarUuid && pp.DeletedAt == null)
                .OrderBy(pp => pp.PeriodNo)
                .ToListAsync();
        }

        public async Task<PayrollPeriod?> GetByUuid(Guid uuid)
        {
            return await _db.PayrollPeriods
                .AsNoTracking()
                .FirstOrDefaultAsync(pp => pp.Uuid == uuid && pp.DeletedAt == null);
        }

        public async Task<PayrollPeriod> Create(CreatePayrollPeriodDTO dto)
        {
            Validate(dto);

            var exists = await _db.PayrollPeriods.AnyAsync(pp =>
                pp.CalendarUuid == dto.CalendarUuid &&
                pp.PeriodNo == dto.PeriodNo &&
                pp.DeletedAt == null);

            if (exists)
                throw new ArgumentException("Ya existe un período con ese número");

            var period = new PayrollPeriod
            {
                Uuid = Guid.CreateVersion7(),
                CalendarUuid = dto.CalendarUuid,
                PeriodNo = dto.PeriodNo,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                PayDate = dto.PayDate,
                Status = EntitiesStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _db.PayrollPeriods.Add(period);
            await _db.SaveChangesAsync();

            return period;
        }


        public async Task<bool> Update(Guid uuid, CreatePayrollPeriodDTO dto)
        {
            Validate(dto);

            var affected = await _db.PayrollPeriods
                .Where(pp => pp.Uuid == uuid && pp.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.StartDate, dto.StartDate)
                    .SetProperty(p => p.EndDate, dto.EndDate)
                    .SetProperty(p => p.PayDate, dto.PayDate)
                    .SetProperty(p => p.UpdatedAt, DateTime.UtcNow)
                );

            return affected == 1;
        }


        public async Task<bool> Delete(Guid uuid, ClaimsPrincipal principal)
        {
            var affected = await _db.PayrollPeriods
                .Where(pp => pp.Uuid == uuid && pp.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.DeletedAt, DateTime.UtcNow)
                    .SetProperty(p => p.DeletedBy, principal.GetPersonId().ToString())
                );

            return affected == 1;
        }


        private static void Validate(CreatePayrollPeriodDTO dto)
        {
            if (dto.EndDate < dto.StartDate)
                throw new ArgumentException("La fecha final no puede ser menor a la inicial");

            if (dto.PayDate < dto.EndDate)
                throw new ArgumentException("La fecha de pago no puede ser menor al fin del período");
        }
    }
}
