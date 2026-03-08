using Aplicacion.DTOs.User;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Infrastructura.Security;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class AccountUseCase
    {
        public readonly TFGContext _db;

        public AccountUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<Account>> GetAllAccounts()
        {
            return await _db.Accounts.AsNoTracking().ToListAsync();
        }

        public async Task<Account?> GetAccountByUuid(Guid uuid)
        {
            return await _db.Accounts.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Uuid == uuid);
        }

        public async Task<Account> CreateAccount(CreateAccountDTO accountDTO) 
        {
            // Validar que todos los datos requeridos estén presentes
            if (accountDTO.EmployeeUuid == Guid.Empty || accountDTO.EmployeeUuid == null)
                throw new ArgumentException("EmployeeUuid es requerido para crear una cuenta.");

            if (accountDTO.CompanyUuid == Guid.Empty || accountDTO.CompanyUuid == null)
                throw new ArgumentException("CompanyUuid es requerido para crear una cuenta.");

            if (accountDTO.PersonUuid == Guid.Empty || accountDTO.PersonUuid == null)
                throw new ArgumentException("PersonUuid es requerido para crear una cuenta.");

            if (accountDTO.RoleUuid == Guid.Empty || accountDTO.RoleUuid == null)
                throw new ArgumentException("RoleUuid es requerido para crear una cuenta.");

            var newAccount = new Account
            {
                Uuid = Guid.CreateVersion7(),
                CompanyUuid = accountDTO.CompanyUuid,
                PersonUuid =  accountDTO.PersonUuid,
                RoleUuid = accountDTO.RoleUuid,
                EmployeeUuid = accountDTO.EmployeeUuid,
                Status = accountDTO.Status ?? EntitiesStatus.Active,
                CreatedAt = DateTime.UtcNow,
            };

            var credentials = Encript.EncriptPassword(accountDTO.Password);

            var newAccountCredential = new AccountCredential
            {
                Uuid = Guid.CreateVersion7(),
                AccountUuid = newAccount.Uuid,
                Password = credentials.hashedPassword,
                Salt = credentials.saltWord,
                CreatedAt = DateTime.UtcNow,
            };

            var newAccountToken = new AccountToken
            {
                Uuid = Guid.CreateVersion7(),
                AccountUuid = newAccount.Uuid,
                RefreshToken = Guid.NewGuid().ToString("N"),
                RefreshTokenExpiration = DateTime.UtcNow,
                TokenVersion = 1,
                CreatedAt = DateTime.UtcNow,
            };

            _db.Accounts.Add(newAccount);
            _db.AccountCredentials.Add(newAccountCredential);
            _db.AccountTokens.Add(newAccountToken);
            await _db.SaveChangesAsync();

            return newAccount;
        }

        public async Task<bool> UpdateAccount(Guid uuid, UpdateAccountDTO accountDTO)
        {
            var affected = await _db.Accounts
                .Where(model => model.Uuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.CompanyUuid, accountDTO.CompanyUuid)
                    .SetProperty(m => m.PersonUuid, accountDTO.PersonUuid)
                    .SetProperty(m => m.RoleUuid, accountDTO.RoleUuid)
                    .SetProperty(m => m.EmployeeUuid, accountDTO.EmployeeUuid)
                    .SetProperty(m => m.Status, accountDTO.Status)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );
            return affected == 1;
        }

        public async Task<bool> UpdatePassword(Guid uuid, string newPassword)
        {
            var newCredential = Encript.EncriptPassword(newPassword);

            var affected = await _db.AccountCredentials
                .Where(model => model.AccountUuid == uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Password, newCredential.hashedPassword)
                    .SetProperty(m => m.Salt, newCredential.saltWord)
                    .SetProperty(m => m.UpdatedAt, DateTime.UtcNow)
                    );
            return affected == 1;
        }

        public async Task<bool> DeleteAccount(Guid uuid, ClaimsPrincipal principal) 
        {
            var affected = await _db.Accounts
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
