using Aplicacion.DTOs;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class DeductionTypeUseCase
    {
        private readonly TFGContext _db;

        public DeductionTypeUseCase(TFGContext db)
        {
            _db = db;
        }


        public async Task<List<DeductionType>> GetAll()
        {
            return await _db.DeductionTypes
                .AsNoTracking()
                .Where(d => d.DeletedAt == null)
                .OrderBy(d => d.Code)
                .ToListAsync();
        }

        public async Task<DeductionType?> GetByUuid(Guid uuid)
        {
            return await _db.DeductionTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Uuid == uuid && d.DeletedAt == null);
        }


        public async Task<DeductionType> Create(UpsertDeductionTypeDTO dto)
        {
            Validate(dto);

            var exists = await _db.DeductionTypes.AnyAsync(d =>
                d.Code == dto.Code && d.DeletedAt == null);

            if (exists)
                throw new ArgumentException("Ya existe una deducción con ese código");

            var entity = new DeductionType
            {
                Uuid = Guid.CreateVersion7(),
                Code = dto.Code.Trim().ToUpper(),
                Name = dto.Name.Trim(),
                Scope = dto.Scope.Trim().ToUpper(),
                CreatedAt = DateTime.UtcNow
            };

            _db.DeductionTypes.Add(entity);
            await _db.SaveChangesAsync();

            return entity;
        }


        public async Task<bool> Update(Guid uuid, UpsertDeductionTypeDTO dto)
        {
            Validate(dto);

            var affected = await _db.DeductionTypes
                .Where(d => d.Uuid == uuid && d.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(d => d.Code, dto.Code.Trim().ToUpper())
                    .SetProperty(d => d.Name, dto.Name.Trim())
                    .SetProperty(d => d.Scope, dto.Scope.Trim().ToUpper())
                    .SetProperty(d => d.UpdatedAt, DateTime.UtcNow)
                );

            return affected == 1;
        }


        public async Task<bool> Delete(Guid uuid, ClaimsPrincipal principal)
        {
            var deduction = await _db.DeductionTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Uuid == uuid && d.DeletedAt == null);

            if (deduction is null)
                return false;

            if (IsProtectedDeductionCode(deduction.Code))
                return false;

            var inUse = await _db.PayslipDeductions
                .AnyAsync(pd => pd.DeductionTypeUuid == uuid);

            if (inUse)
                return false;

            var affected = await _db.DeductionTypes
                .Where(d => d.Uuid == uuid && d.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(d => d.DeletedAt, DateTime.UtcNow)
                    .SetProperty(d => d.DeletedBy, principal.GetPersonId().ToString())
                );

            return affected == 1;
        }

        public async Task CreateIfNotExists(string code, string name, string scope)
        {
            var exists = await _db.DeductionTypes.AnyAsync(e => e.Code == code);
            if (exists) return;

            _db.DeductionTypes.Add(new DeductionType
            {
                Uuid = Guid.CreateVersion7(),
                Code = code,
                Name = name,
                Scope = scope,
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
        }


        public async Task<DeductionType> GetByCode(string code)
        {             
            var deductionType = await _db.DeductionTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Code == code && d.DeletedAt == null);
            if (deductionType == null)
                throw new KeyNotFoundException("Tipo de deducción no encontrado");
            return deductionType;
        }

        private static void Validate(UpsertDeductionTypeDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Code))
                throw new ArgumentException("El código es obligatorio");

            if (string.IsNullOrWhiteSpace(dto.Name))
                throw new ArgumentException("El nombre es obligatorio");

            if (dto.Scope != "EMPLOYEE" && dto.Scope != "EMPLOYER")
                throw new ArgumentException("El scope debe ser EMPLOYEE o EMPLOYER");
        }

        private static bool IsProtectedDeductionCode(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return false;

            var normalized = code.Trim().ToUpperInvariant();
            return normalized is "CCSS_SEM" or "CCSS_IVM" or "BANCO_POPULAR_EMP" or "CCSS_BPOP_TOTAL" or "RENTA";
        }
    }
}
