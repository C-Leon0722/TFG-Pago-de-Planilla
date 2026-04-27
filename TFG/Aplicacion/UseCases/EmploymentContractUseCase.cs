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
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            return await _db.EmploymentContracts
                .AsNoTracking()
                .Where(c =>
                    c.EmployeeUuid == employeeUuid &&
                    c.DeletedAt == null &&
                    c.StartDate <= today &&
                    (c.EndDate == null || c.EndDate >= today))
                .OrderByDescending(c => c.StartDate)
                .FirstOrDefaultAsync();
        }

        public async Task<EmploymentContract> Create(UpsertEmploymentContractDTO dto, bool allowPastDates = false)
        {
            await ValidateAsync(dto, isCreation: true, allowPastDates: allowPastDates);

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

        public async Task<bool> Update(Guid uuid, UpsertEmploymentContractDTO dto)
        {
            await ValidateAsync(dto);

            var existing = await _db.EmploymentContracts
                .FirstOrDefaultAsync(c => c.Uuid == uuid && c.DeletedAt == null);

            if (existing is null)
                return false;

            var employeeHireDate = await GetEmployeeHireDateAsync(existing.EmployeeUuid);

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var shouldVersion = existing.StartDate <= today;

            if (!shouldVersion)
            {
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

            var effectiveStartDate = dto.StartDate > today ? dto.StartDate : today;
            if (effectiveStartDate < employeeHireDate)
                throw new ArgumentException("La fecha de inicio del contrato no puede ser menor a la fecha de ingreso del colaborador.");

            var effectiveEndDate = dto.EndDate;

            if (effectiveEndDate.HasValue && effectiveEndDate.Value < effectiveStartDate)
                throw new ArgumentException("La fecha final no puede ser menor a la fecha de inicio efectiva.");

            existing.Status = EntitiesStatus.Inactive;
            existing.EndDate = effectiveStartDate.AddDays(-1);
            existing.UpdatedAt = DateTime.UtcNow;

            var newContract = new EmploymentContract
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = existing.EmployeeUuid,
                StartDate = effectiveStartDate,
                EndDate = effectiveEndDate,
                SalaryType = dto.SalaryType,
                BaseSalary = dto.BaseSalary,
                PayFrequency = dto.PayFrequency,
                Currency = dto.Currency,
                WorkScheduleUuid = dto.WorkScheduleUuid,
                Status = EntitiesStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            _db.EmploymentContracts.Add(newContract);
            await _db.SaveChangesAsync();

            return true;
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

        private async Task ValidateAsync(UpsertEmploymentContractDTO dto, bool isCreation = false, bool allowPastDates = false)
        {
            if (dto.BaseSalary <= 0)
                throw new ArgumentException("El salario base debe ser mayor a 0");

            if (!allowPastDates)
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                if (isCreation && dto.StartDate <= today)
                    throw new ArgumentException("La fecha de inicio de contrato debe ser una fecha futura.");
            }

            if (dto.EndDate.HasValue && dto.EndDate < dto.StartDate)
                throw new ArgumentException("La fecha final no puede ser menor a la inicial");

            if (string.IsNullOrWhiteSpace(dto.Currency))
                throw new ArgumentException("La moneda es obligatoria");

            var employeeHireDate = await GetEmployeeHireDateAsync(dto.EmployeeUuid);
            if (dto.StartDate < employeeHireDate)
                throw new ArgumentException("La fecha de inicio del contrato no puede ser menor a la fecha de ingreso del colaborador.");
        }

        private async Task<DateOnly> GetEmployeeHireDateAsync(Guid employeeUuid)
        {
            var hireDate = await _db.Employees
                .Where(e => e.Uuid == employeeUuid && e.DeletedAt == null)
                .Select(e => (DateOnly?)e.HireDate)
                .FirstOrDefaultAsync();

            if (!hireDate.HasValue)
                throw new ArgumentException("No se encontró el colaborador para validar la fecha de ingreso.");

            return hireDate.Value;
        }
    }
}
