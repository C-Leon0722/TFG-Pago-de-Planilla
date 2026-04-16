using Aplicacion.DTOs.User;
using Aplicacion.Services;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class PersonUseCase
    {
        public readonly TFGContext _db;

        public PersonUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<Person>> GetAllPeople()
        {
            return await _db.People.AsNoTracking().ToListAsync();
        }

        public async Task<Person?> GetPersonByUuid(Guid uuid)
        {
            return await _db.People.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid);
        }

        public async Task<Person> CreatePerson(UpsertPersonDTO personDTO) 
        {

            if (!ValidationService.IsValidEmail(personDTO.Email)) 
            {
                throw new ArgumentException("Invalid email format.");
            }

            var newPerson = new Person
            {
                Uuid = Guid.CreateVersion7(),
                NationalId = personDTO.NationalId,
                FirstName = personDTO.FirstName,
                LastName = personDTO.LastName,
                Email = personDTO.Email,
                Phone = personDTO.Phone,
                DateOfBirth = personDTO.DateOfBirth,
                Address = personDTO.Address,
                DistrictUuid = personDTO.DistrictUuid,
                ValidChildrenCount = personDTO.ValidChildrenCount,
                SpouseCredit = personDTO.SpouseCredit,
                CreatedAt = DateTime.UtcNow,
            };

            _db.People.Add(newPerson);
            await _db.SaveChangesAsync();

            return newPerson;
        }

        public async Task<bool> UpdatePerson(Guid uuid, UpsertPersonDTO personDTO)
        {
            var affected = await _db.People
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.NationalId, personDTO.NationalId)
                    .SetProperty(m => m.FirstName, personDTO.FirstName)
                    .SetProperty(m => m.LastName, personDTO.LastName)
                    .SetProperty(m => m.Email, personDTO.Email)
                    .SetProperty(m => m.Phone, personDTO.Phone)
                    .SetProperty(m => m.DateOfBirth, personDTO.DateOfBirth)
                    .SetProperty(m => m.Address, personDTO.Address)
                    .SetProperty(m => m.DistrictUuid, personDTO.DistrictUuid)
                    .SetProperty(m => m.ValidChildrenCount, personDTO.ValidChildrenCount)
                    .SetProperty(m => m.SpouseCredit, personDTO.SpouseCredit)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );

            return affected == 1;
        }

        public async Task<bool> DeletePerson(Guid uuid, ClaimsPrincipal principal) 
        {
            var affected = await _db.People
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.DeletedAt, DateTime.UtcNow)
                    .SetProperty(m => m.DeletedBy, principal.GetPersonId())
            );

            return affected == 1;
        }

    }
}
