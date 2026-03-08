using Aplicacion.DTOs.Employee;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class EmployeeUseCase
    {
        public readonly TFGContext _db;

        private static readonly HashSet<string> MandatoryEmployeeDeductionCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            "CCSS_SEM",
            "CCSS_IVM",
            "BANCO_POPULAR_EMP",
            "RENTA"
        };

        public EmployeeUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<Employee>> GetAllEmployees()
        {
            return await _db.Employees.AsNoTracking().ToListAsync();
        }

        public async Task<Employee?> GetEmployeeByUuid(Guid uuid)
        {
            return await _db.Employees.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid);
        }

        public async Task<Employee> CreateEmployee(UpsertEmployeeDTO employeeDTO) 
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (employeeDTO.HireDate > today)
            {
                throw new ArgumentException("La fecha de ingreso no puede ser una fecha futura.");
            }

            var newEmployee = new Employee
            {
                Uuid = Guid.CreateVersion7(),
                CompanyUuid = employeeDTO.CompanyUuid,
                PersonUuid = employeeDTO.PersonUuid,
                DepartmentUuid = employeeDTO.DepartmentUuid,
                JobPositionUuid = employeeDTO.JobPositionUuid,
                HireDate = employeeDTO.HireDate,
                Status = employeeDTO.Status,
                CreatedAt = DateTime.UtcNow,
            };

            _db.Employees.Add(newEmployee);
            await _db.SaveChangesAsync();

            await EnsureMandatoryEmployeeDeductions(newEmployee.Uuid, employeeDTO.HireDate);

            return newEmployee;
        }

        public async Task<bool> UpdateEmployee(Guid uuid, UpsertEmployeeDTO employeeDTO)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (employeeDTO.HireDate > today)
            {
                throw new ArgumentException("La fecha de ingreso no puede ser una fecha futura.");
            }

            var affected = await _db.Employees
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.CompanyUuid, employeeDTO.CompanyUuid)
                    .SetProperty(m => m.PersonUuid, employeeDTO.PersonUuid)
                    .SetProperty(m => m.DepartmentUuid, employeeDTO.DepartmentUuid)
                    .SetProperty(m => m.JobPositionUuid, employeeDTO.JobPositionUuid)
                    .SetProperty(m => m.HireDate, employeeDTO.HireDate)
                    .SetProperty(m => m.Status, employeeDTO.Status)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );

            return affected == 1;
        }

        public async Task<bool> UpdateEmployeeStatus( Guid uuid, string status)
        {
            var affected = await _db.Employees
                .Where(e => e.Uuid == uuid && e.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(e => e.Status, status)
                    .SetProperty(e => e.UpdatedAt, DateTime.UtcNow)
                );

            return affected == 1;
        }

        public async Task<bool> DeleteEmployee(Guid uuid, ClaimsPrincipal principal) 
        {
            var affected = await _db.Employees
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.DeletedAt, DateTime.UtcNow)
                    .SetProperty(m => m.Status, EntitiesStatus.Deleted)
                    .SetProperty(m => m.DeletedBy, principal.GetPersonId())
            );

            return affected == 1;
        }

        private async Task EnsureMandatoryEmployeeDeductions(Guid employeeUuid, DateOnly startDate)
        {
            var mandatoryTypes = await _db.DeductionTypes
                .Where(d => d.Scope == "EMPLOYEE" && d.DeletedAt == null && MandatoryEmployeeDeductionCodes.Contains(d.Code))
                .ToListAsync();

            foreach (var type in mandatoryTypes)
            {
                var exists = await _db.EmployeeDeductions.AnyAsync(ed =>
                    ed.EmployeeUuid == employeeUuid &&
                    ed.DeductionTypeUuid == type.Uuid &&
                    ed.DeletedAt == null);

                if (exists)
                    continue;

                _db.EmployeeDeductions.Add(new EmployeeDeduction
                {
                    Uuid = Guid.CreateVersion7(),
                    EmployeeUuid = employeeUuid,
                    DeductionTypeUuid = type.Uuid,
                    Amount = 1m,
                    StartDate = startDate,
                    EndDate = null,
                    Frequency = "BIWEEKLY",
                    Status = EntitiesStatus.Active,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();
        }
    }
}
