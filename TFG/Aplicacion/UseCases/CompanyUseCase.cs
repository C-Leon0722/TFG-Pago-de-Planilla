using Aplicacion.DTOs.Companies;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class CompanyUseCase
    {
        public readonly TFGContext _db;

        public CompanyUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<Company>> GetAllCompanies()
        {
            return await _db.Companies.AsNoTracking().ToListAsync();
        }

        public async Task<Company?> GetCompanyByUuid(Guid uuid)
        {
            return await _db.Companies.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid);
        }

        public async Task<Company> CreateCompany(UpsertCompanyDTO companyDTO) 
        {

            var newCompany = new Company
            {
                Uuid = Guid.CreateVersion7(),
                Name = companyDTO.Name,
                LegalId = companyDTO.LegalId,
                CountryCode = companyDTO.CountryCode,
                Status = companyDTO.Status,
                CreatedAt = DateTime.UtcNow,
            };

            _db.Companies.Add(newCompany);
            await _db.SaveChangesAsync();

            return newCompany;
        }

        public async Task<bool> UpdateCompany(Guid uuid, UpsertCompanyDTO companyDTO)
        {
            var affected = await _db.Companies
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Name, companyDTO.Name)
                    .SetProperty(m => m.LegalId, companyDTO.LegalId)
                    .SetProperty(m => m.CountryCode, companyDTO.CountryCode)
                    .SetProperty(m => m.Status, companyDTO.Status)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );

            return affected == 1;
        }

        public async Task<bool> DeleteCompany(Guid uuid, ClaimsPrincipal principal) 
        {
            var affected = await _db.Companies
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
