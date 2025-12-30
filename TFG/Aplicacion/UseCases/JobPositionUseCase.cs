using Aplicacion.DTOs.Companies;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class JobPositionUseCase
    {
        public readonly TFGContext _db;

        public JobPositionUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<JobPosition>> GetAllJobPositions()
        {
            return await _db.JobPositions.AsNoTracking().ToListAsync();
        }

        public async Task<JobPosition?> GetJobPositionByUuid(Guid uuid)
        {
            return await _db.JobPositions.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid);
        }

        public async Task<JobPosition> CreateJobPosition(UpsertJobPositionDTO jobPositionDTO) 
        {

            var newJobPosition = new JobPosition
            {
                Uuid = Guid.CreateVersion7(),
                Name = jobPositionDTO.Name,
                CompanyUuid = jobPositionDTO.CompanyUuid,
                Status = jobPositionDTO.Status,
                CreatedAt = DateTime.UtcNow,
            };

            _db.JobPositions.Add(newJobPosition);
            await _db.SaveChangesAsync();

            return newJobPosition;
        }

        public async Task<bool> UpdateJobPosition(Guid uuid, UpsertJobPositionDTO jobPositionDTO)
        {
            var affected = await _db.JobPositions
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Name, jobPositionDTO.Name)
                    .SetProperty(m => m.CompanyUuid, jobPositionDTO.CompanyUuid)
                    .SetProperty(m => m.Status, jobPositionDTO.Status)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );

            return affected == 1;
        }

        public async Task<bool> DeleteJobPosition(Guid uuid, ClaimsPrincipal principal) 
        {
            var affected = await _db.JobPositions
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
