using Aplicacion.DTOs.User;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class RoleUseCase
    {
        public readonly TFGContext _db;

        public RoleUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<Role>> GetAllRoles()
        {
            return await _db.Roles.AsNoTracking().ToListAsync();
        }

        public async Task<Role?> GetRoleByUuid(Guid uuid)
        {
            return await _db.Roles.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid);
        }

        public async Task<Role> CreateRole(UpsertRoleDTO roleDTO) 
        {

            var newRole = new Role
            {
                Uuid = Guid.CreateVersion7(),
                Name = roleDTO.Name,
                Level = roleDTO.Level,
                Status = string.IsNullOrWhiteSpace(roleDTO.Status) ? EntitiesStatus.Active : roleDTO.Status,
                CreatedAt = DateTime.UtcNow,
            };

            _db.Roles.Add(newRole);
            await _db.SaveChangesAsync();

            return newRole;
        }

        public async Task<bool> UpdateRole(Guid uuid, UpsertRoleDTO roleDTO)
        {
            var affected = await _db.Roles
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Name, roleDTO.Name)
                    .SetProperty(m => m.Level, roleDTO.Level)
                    .SetProperty(m => m.Status, roleDTO.Status)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );

            return affected == 1;
        }

        public async Task<bool> DeleteRole(Guid uuid, ClaimsPrincipal principal) 
        {
            var affected = await _db.Roles
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.DeletedAt, DateTime.UtcNow)
                    .SetProperty(m => m.Status, EntitiesStatus.Deleted)
                    .SetProperty(m => m.DeletedBy, principal.GetPersonId())
            );

            return affected == 1;
        }


        public async Task CreateIfNotExists(string name, int level)
        {
            var exists = await _db.Roles.AnyAsync(e => e.Name == name);
            if (exists) return;

            _db.Roles.Add(new Role
            {
                Uuid = Guid.CreateVersion7(),
                Name = name,
                Level = level,
                Status = EntitiesStatus.Active,
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
        }

        public async Task CreateIfNotExists(Guid uuid, string name, int level)
        {
            var exists = await _db.Roles.AnyAsync(e => e.Uuid == uuid || e.Name == name);
            if (exists) return;

            _db.Roles.Add(new Role
            {
                Uuid = uuid,
                Name = name,
                Level = level,
                Status = EntitiesStatus.Active,
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
        }

    }
}
