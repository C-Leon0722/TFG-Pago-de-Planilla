using Aplicacion.DTOs.Holidays;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace Aplicacion.UseCases
{
    public class HolidayUseCase
    {
        private readonly TFGContext _db;

        public HolidayUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<Holiday>> GetByCompany(Guid companyUuid)
        {
            return await _db.Holidays
                .AsNoTracking()
                .Where(h =>
                    h.CompanyUuid == companyUuid &&
                    h.DeletedAt == null)
                .OrderBy(h => h.Date)
                .ToListAsync();
        }

        public async Task<Holiday?> GetByUuid(Guid uuid)
        {
            return await _db.Holidays
                .AsNoTracking()
                .FirstOrDefaultAsync(h =>
                    h.Uuid == uuid &&
                    h.DeletedAt == null);
        }

        public async Task<Holiday> Create(UpsertHolidayDTO dto)
        {
            Validate(dto);

            var exists = await _db.Holidays.AnyAsync(h =>
                h.CompanyUuid == dto.CompanyUuid &&
                h.Date == dto.Date &&
                h.DeletedAt == null);

            if (exists)
                throw new ArgumentException(
                    "Ya existe un feriado para esa fecha");

            var holiday = new Holiday
            {
                Uuid = Guid.CreateVersion7(),
                CompanyUuid = dto.CompanyUuid,
                Date = dto.Date,
                Name = dto.Name,
                IsMandatory = dto.IsMandatory,
                CreatedAt = DateTime.UtcNow
            };

            _db.Holidays.Add(holiday);
            await _db.SaveChangesAsync();

            return holiday;
        }

        public async Task<bool> Update(Guid uuid, UpsertHolidayDTO dto)
        {
            Validate(dto);

            var affected = await _db.Holidays
                .Where(h =>
                    h.Uuid == uuid &&
                    h.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(h => h.Date, dto.Date)
                    .SetProperty(h => h.Name, dto.Name)
                    .SetProperty(h => h.IsMandatory, dto.IsMandatory)
                    .SetProperty(h => h.UpdatedAt, DateTime.UtcNow)
                );

            return affected == 1;
        }

        public async Task<bool> Delete(Guid uuid, ClaimsPrincipal principal)
        {
            var affected = await _db.Holidays
                .Where(h =>
                    h.Uuid == uuid &&
                    h.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(h => h.DeletedAt, DateTime.UtcNow)
                    .SetProperty(h => h.DeletedBy,principal.GetPersonId().ToString())
                );

            return affected == 1;
        }

        private static void Validate(UpsertHolidayDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                throw new ArgumentException("El nombre es obligatorio");
        }
    }
}
