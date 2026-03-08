using Aplicacion.DTOs.Employee;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class EmployeeDeductionUseCase
    {
        private readonly TFGContext _db;

        public EmployeeDeductionUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<EmployeeDeduction>> GetByEmployee(Guid employeeUuid)
        {
            return await _db.EmployeeDeductions
                .AsNoTracking()
                .Where(ed =>
                    ed.EmployeeUuid == employeeUuid &&
                    ed.DeletedAt == null)
                .OrderByDescending(ed => ed.StartDate)
                .ToListAsync();
        }

        public async Task<EmployeeDeduction?> GetByUuid(Guid uuid)
        {
            return await _db.EmployeeDeductions
                .AsNoTracking()
                .FirstOrDefaultAsync(ed =>
                    ed.Uuid == uuid &&
                    ed.DeletedAt == null);
        }

        public async Task<EmployeeDeduction> Create( UpsertEmployeeDeductionDTO dto)
        {
            Validate(dto);

            var entity = new EmployeeDeduction
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = dto.EmployeeUuid,
                DeductionTypeUuid = dto.DeductionTypeUuid,
                Amount = dto.Amount,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Frequency = dto.Frequency,
                Status = dto.Status,
                CreatedAt = DateTime.UtcNow
            };

            _db.EmployeeDeductions.Add(entity);
            await _db.SaveChangesAsync();

            return entity;
        }

        public async Task<bool> Update( Guid uuid, UpsertEmployeeDeductionDTO dto)
        {
            Validate(dto);

            var affected = await _db.EmployeeDeductions
                .Where(ed =>
                    ed.Uuid == uuid &&
                    ed.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(e => e.EmployeeUuid, dto.EmployeeUuid)
                    .SetProperty(e => e.DeductionTypeUuid, dto.DeductionTypeUuid)
                    .SetProperty(e => e.Amount, dto.Amount)
                    .SetProperty(e => e.StartDate, dto.StartDate)
                    .SetProperty(e => e.EndDate, dto.EndDate)
                    .SetProperty(e => e.Frequency, dto.Frequency)
                    .SetProperty(e => e.Status, dto.Status)
                    .SetProperty(e => e.UpdatedAt, DateTime.UtcNow)
                );

            return affected == 1;
        }

        public async Task<bool> Delete(Guid uuid, ClaimsPrincipal principal)
        {
            var deduction = await _db.EmployeeDeductions
                .AsNoTracking()
                .Include(ed => ed.DeductionTypeUu)
                .FirstOrDefaultAsync(ed => ed.Uuid == uuid && ed.DeletedAt == null);

            if (deduction is null)
                return false;

            var code = deduction.DeductionTypeUu?.Code?.Trim().ToUpperInvariant();
            if (code is "CCSS_SEM" or "CCSS_IVM" or "BANCO_POPULAR_EMP" or "CCSS_BPOP_TOTAL" or "RENTA")
                return false;

            var affected = await _db.EmployeeDeductions
                .Where(ed =>
                    ed.Uuid == uuid &&
                    ed.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(e => e.Status, EntitiesStatus.Inactive)
                    .SetProperty(e => e.DeletedAt, DateTime.UtcNow)
                    .SetProperty(e => e.DeletedBy,
                        principal.GetPersonId().ToString())
                );

            return affected == 1;
        }

        private static void Validate(UpsertEmployeeDeductionDTO dto)
        {
            if (dto.Amount <= 0)
                throw new ArgumentException("El monto debe ser mayor a 0");

            if (dto.EndDate.HasValue && dto.EndDate < dto.StartDate)
                throw new ArgumentException("La fecha final no puede ser menor a la inicial");

            if (string.IsNullOrWhiteSpace(dto.Status))
                throw new ArgumentException("El estado es obligatorio");
        }
    }
}
