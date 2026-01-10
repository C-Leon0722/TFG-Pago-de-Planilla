using Aplicacion.DTOs.Employee;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace Aplicacion.UseCases
{
    public class EmploymentContractUseCase
    {
        private readonly TFGContext _db;

        public EmploymentContractUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<EmploymentContract>> GetByEmployee(Guid employeeUuid)
        {
            return await _db.EmploymentContracts
                .AsNoTracking()
                .Where(c =>
                    c.EmployeeUuid == employeeUuid &&
                    c.DeletedAt == null)
                .OrderByDescending(c => c.StartDate)
                .ToListAsync();
        }

        public async Task<EmploymentContract?> GetActive(Guid employeeUuid)
        {
            return await _db.EmploymentContracts
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.EmployeeUuid == employeeUuid &&
                    c.Status == EntitiesStatus.Active &&
                    c.DeletedAt == null);
        }

        public async Task<EmploymentContract> Create(UpsertEmploymentContractDTO dto, ClaimsPrincipal principal)
        {
            Validate(dto);

            // Cerrar contrato activo si existe
            var active = await _db.EmploymentContracts
                .FirstOrDefaultAsync(c =>
                    c.EmployeeUuid == dto.EmployeeUuid &&
                    c.Status == EntitiesStatus.Active &&
                    c.DeletedAt == null);

            if (active != null)
            {
                active.Status = EntitiesStatus.Inactive;
                active.EndDate = dto.StartDate.AddDays(-1);
                active.UpdatedAt = DateTime.UtcNow;
            }

            var contract = new EmploymentContract
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = dto.EmployeeUuid,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                SalaryType = dto.SalaryType,
                BaseSalary = dto.BaseSalary,
                PayFrequency = dto.PayFrequency,
                Currency = dto.Currency,
                WorkScheduleUuid = dto.WorkScheduleUuid,
                Status = EntitiesStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            _db.EmploymentContracts.Add(contract);
            await _db.SaveChangesAsync();

            return contract;
        }

        public async Task<bool> Update( Guid uuid, UpsertEmploymentContractDTO dto)
        {
            Validate(dto);

            var affected = await _db.EmploymentContracts
                .Where(c =>
                    c.Uuid == uuid &&
                    c.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(c => c.StartDate, dto.StartDate)
                    .SetProperty(c => c.EndDate, dto.EndDate)
                    .SetProperty(c => c.SalaryType, dto.SalaryType)
                    .SetProperty(c => c.BaseSalary, dto.BaseSalary)
                    .SetProperty(c => c.PayFrequency, dto.PayFrequency)
                    .SetProperty(c => c.Currency, dto.Currency)
                    .SetProperty(c => c.WorkScheduleUuid, dto.WorkScheduleUuid)
                    .SetProperty(c => c.UpdatedAt, DateTime.UtcNow)
                );

            return affected == 1;
        }


        public async Task<bool> Delete(Guid uuid, ClaimsPrincipal principal)
        {
            var affected = await _db.EmploymentContracts
                .Where(c =>
                    c.Uuid == uuid &&
                    c.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(c => c.Status, EntitiesStatus.Inactive)
                    .SetProperty(c => c.DeletedAt, DateTime.UtcNow)
                    .SetProperty(c => c.DeletedBy, principal.GetPersonId().ToString())
                );

            return affected == 1;
        }


        private static void Validate(UpsertEmploymentContractDTO dto)
        {
            if (dto.BaseSalary <= 0)
                throw new ArgumentException("El salario base debe ser mayor a 0");

            if (dto.EndDate.HasValue && dto.EndDate < dto.StartDate)
                throw new ArgumentException("La fecha final no puede ser menor a la inicial");

            if (string.IsNullOrWhiteSpace(dto.Currency))
                throw new ArgumentException("La moneda es obligatoria");
        }
    }
}
