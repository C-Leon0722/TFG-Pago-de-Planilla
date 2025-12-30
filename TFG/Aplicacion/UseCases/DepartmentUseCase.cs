using Aplicacion.DTOs.Companies;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class DepartmentUseCase
    {
        public readonly TFGContext _db;

        public DepartmentUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<Department>> GetAllCompanies()
        {
            return await _db.Departments.AsNoTracking().ToListAsync();
        }

        public async Task<Department?> GetDepartmentByUuid(Guid uuid)
        {
            return await _db.Departments.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid);
        }

        public async Task<Department> CreateDepartment(UpsertDepartmentDTO departmentDTO) 
        {

            var newDepartment = new Department
            {
                Uuid = Guid.CreateVersion7(),
                Name = departmentDTO.Name,
                CompanyUuid = departmentDTO.CompanyUuid,
                Status = departmentDTO.Status,
                CreatedAt = DateTime.UtcNow,
            };

            _db.Departments.Add(newDepartment);
            await _db.SaveChangesAsync();

            return newDepartment;
        }

        public async Task<bool> UpdateDepartment(Guid uuid, UpsertDepartmentDTO departmentDTO)
        {
            var affected = await _db.Departments
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Name, departmentDTO.Name)
                    .SetProperty(m => m.CompanyUuid, departmentDTO.CompanyUuid)
                    .SetProperty(m => m.Status, departmentDTO.Status)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );

            return affected == 1;
        }

        public async Task<bool> DeleteDepartment(Guid uuid, ClaimsPrincipal principal) 
        {
            var affected = await _db.Departments
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.DeletedAt, DateTime.UtcNow)
                    .SetProperty(m => m.Status, EntitiesStatus.Deleted)
                    .SetProperty(m => m.DeletedBy, principal.GetPersonId())
            );

            return affected == 1;
        }

    }
}
