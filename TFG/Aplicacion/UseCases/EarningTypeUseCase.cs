using Aplicacion.DTOs;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class EarningTypeUseCase
    {
        private readonly TFGContext _db;

        public EarningTypeUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<EarningType>> GetAll()
        {
            return await _db.EarningTypes
                .AsNoTracking()
                .Where(e => e.DeletedAt == null)
                .OrderBy(e => e.Code)
                .ToListAsync();
        }

        public async Task<EarningType?> GetByUuid(Guid uuid)
        {
            return await _db.EarningTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.Uuid == uuid &&
                    e.DeletedAt == null);
        }

        public async Task<EarningType> Create( UpsertEarningTypeDTO dto)
        {
            Validate(dto);

            var exists = await _db.EarningTypes.AnyAsync(e =>
                e.Code == dto.Code &&
                e.DeletedAt == null);

            if (exists)
                throw new ArgumentException(
                    "Ya existe un tipo de ingreso con ese código");

            var earningType = new EarningType
            {
                Uuid = Guid.CreateVersion7(),
                Code = dto.Code.Trim().ToUpper(),
                Name = dto.Name.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _db.EarningTypes.Add(earningType);
            await _db.SaveChangesAsync();

            return earningType;
        }

        public async Task<bool> Update(Guid uuid, UpsertEarningTypeDTO dto)
        {
            Validate(dto);

            var affected = await _db.EarningTypes
                .Where(e =>
                    e.Uuid == uuid &&
                    e.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(e => e.Code, dto.Code.Trim().ToUpper())
                    .SetProperty(e => e.Name, dto.Name.Trim())
                    .SetProperty(e => e.UpdatedAt, DateTime.UtcNow)
                );

            return affected == 1;
        }


        public async Task<bool> Delete( Guid uuid, ClaimsPrincipal principal)
        {
            var inUse = await _db.PayslipEarnings
                .AnyAsync(pe =>
                    pe.EarningTypeUuid == uuid);

            if (inUse)
                return false;

            var affected = await _db.EarningTypes
                .Where(e =>
                    e.Uuid == uuid &&
                    e.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(e => e.DeletedAt, DateTime.UtcNow)
                    .SetProperty(e => e.DeletedBy, principal.GetPersonId().ToString())
                );

            return affected == 1;
        }

        public async Task CreateIfNotExists(string code, string name)
        {
            var exists = await _db.EarningTypes.AnyAsync(e => e.Code == code);
            if (exists) return;

            _db.EarningTypes.Add(new EarningType
            {
                Uuid = Guid.CreateVersion7(),
                Code = code,
                Name = name,
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
        }

        private static void Validate(UpsertEarningTypeDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Code))
                throw new ArgumentException("El código es obligatorio");

            if (string.IsNullOrWhiteSpace(dto.Name))
                throw new ArgumentException("El nombre es obligatorio");
        }
    }
}
