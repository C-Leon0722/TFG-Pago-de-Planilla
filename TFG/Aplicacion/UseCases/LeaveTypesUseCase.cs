using Aplicacion.DTOs.Companies;
using Aplicacion.DTOs.User;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class LeaveTypeUseCase
    {
        public readonly TFGContext _db;

        public LeaveTypeUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<LeaveType>> GetAllLeaveTypes()
        {
            return await _db.LeaveTypes.AsNoTracking()
                .Where(lt => lt.DeletedAt == null)
                .ToListAsync();
        }

        public async Task<LeaveType?> GetLeaveTypeByUuid(Guid uuid)
        {
            return await _db.LeaveTypes.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid);
        }

        public async Task<LeaveType> CreateLeaveType(UpsertLeaveTypeDTO typeDTO) 
        {

            var newLeaveType = new LeaveType
            {
                Uuid = Guid.CreateVersion7(),
                Code = typeDTO.Code,
                Name = typeDTO.Name,
                CountsAsWork = typeDTO.CountsAsWork,
                PaidPolicy = typeDTO.PaidPolicy,
                CreatedAt = DateTime.UtcNow,
            };

            _db.LeaveTypes.Add(newLeaveType);
            await _db.SaveChangesAsync();

            return newLeaveType;
        }

        public async Task<bool> UpdateLeaveType(Guid uuid, UpsertLeaveTypeDTO typeDTO)
        {
            var affected = await _db.LeaveTypes
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Name, typeDTO.Name)
                    .SetProperty(m => m.Code, typeDTO.Code)
                    .SetProperty(m => m.CountsAsWork, typeDTO.CountsAsWork)
                    .SetProperty(m => m.PaidPolicy, typeDTO.PaidPolicy)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );

            return affected == 1;
        }

        public async Task<bool> DeleteLeaveType(Guid uuid, ClaimsPrincipal principal) 
        {
            var affected = await _db.LeaveTypes
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.DeletedAt, DateTime.UtcNow)
                    .SetProperty(m => m.DeletedBy, principal.GetPersonId())
            );

            return affected == 1;
        }

        public async Task CreateIfNotExists(string code, string name, bool countsAsWork, string paidPolicy)
        {
            var exists = await _db.LeaveTypes
                .AnyAsync(l => l.Code == code && l.DeletedAt == null);

            if (exists)
                return;

            var entity = new LeaveType
            {
                Uuid = Guid.CreateVersion7(),
                Code = code,
                Name = name,
                CountsAsWork = countsAsWork,
                PaidPolicy = paidPolicy,
                CreatedAt = DateTime.UtcNow
            };

            _db.LeaveTypes.Add(entity);

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sqlEx && sqlEx.Number == 2627)
            {
                _db.Entry(entity).State = EntityState.Detached;
            }
        }
    }
}
