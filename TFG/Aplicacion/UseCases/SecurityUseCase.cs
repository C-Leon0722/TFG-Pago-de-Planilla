using Aplicacion.DTOs.Security;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.UseCases;

public class SecurityUseCase
{
    private readonly TFGContext _db;
    private readonly AccountUseCase _accountUseCase;

    public SecurityUseCase(TFGContext db, AccountUseCase accountUseCase)
    {
        _db = db;
        _accountUseCase = accountUseCase;
    }

    public async Task<List<AccountSecurityDTO>> GetAccountsByCompanyAsync(Guid companyUuid)
    {
        return await _db.Accounts
            .AsNoTracking()
            .Include(a => a.PersonUu)
            .Include(a => a.RoleUu)
            .Where(a => a.CompanyUuid == companyUuid && a.DeletedAt == null)
            .OrderByDescending(a => a.UpdatedAt ?? a.CreatedAt)
            .Select(a => new AccountSecurityDTO
            {
                Uuid = a.Uuid,
                PersonName = $"{a.PersonUu.FirstName} {a.PersonUu.LastName}",
                RoleName = a.RoleUu.Name,
                Status = a.Status,
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt,
                LastLogin = null
            })
            .ToListAsync();
    }

    public async Task<bool> ToggleAccountStatusAsync(Guid accountUuid, string newStatus, Guid? currentAccountUuid = null)
    {
        if (string.IsNullOrWhiteSpace(newStatus) || (newStatus != "ACTIVE" && newStatus != "INACTIVE"))
            throw new ArgumentException("Estado inválido");

        if (newStatus == "INACTIVE" && currentAccountUuid.HasValue && currentAccountUuid.Value == accountUuid)
            throw new ArgumentException("No puedes desactivar la cuenta que estás utilizando actualmente.");

        if (newStatus == "ACTIVE")
            await EnsureCanActivateAccount(accountUuid);

        var affected = await _db.Accounts
            .Where(a => a.Uuid == accountUuid && a.DeletedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Status, newStatus)
                .SetProperty(a => a.UpdatedAt, DateTime.UtcNow));

        return affected == 1;
    }

    public async Task<bool> DeactivateAccountAsync(Guid accountUuid, Guid? currentAccountUuid = null)
    {
        if (currentAccountUuid.HasValue && currentAccountUuid.Value == accountUuid)
            throw new ArgumentException("No puedes desactivar la cuenta que estás utilizando actualmente.");

        var affected = await _db.Accounts
            .Where(a => a.Uuid == accountUuid && a.DeletedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Status, "INACTIVE")
                .SetProperty(a => a.UpdatedAt, DateTime.UtcNow));

        return affected == 1;
    }

    public async Task<bool> ActivateAccountAsync(Guid accountUuid)
    {
        await EnsureCanActivateAccount(accountUuid);

        var affected = await _db.Accounts
            .Where(a => a.Uuid == accountUuid && a.DeletedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Status, "ACTIVE")
                .SetProperty(a => a.UpdatedAt, DateTime.UtcNow));

        return affected == 1;
    }

    public async Task<bool> UpdateAccountPasswordAsync(Guid accountUuid, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword))
            throw new ArgumentException("La nueva contraseña es requerida.");

        var accountExists = await _db.Accounts.AnyAsync(a => a.Uuid == accountUuid && a.DeletedAt == null);
        if (!accountExists)
            return false;

        var updated = await _accountUseCase.UpdatePassword(accountUuid, newPassword);
        if (!updated)
            return false;

        var tokens = await _db.AccountTokens
            .Where(t => t.AccountUuid == accountUuid)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.RefreshToken = $"revoked-{Guid.NewGuid():N}";
            token.RefreshTokenExpiration = DateTime.UtcNow;
            token.RevokedAt = DateTime.UtcNow;
            token.TokenVersion += 1;
        }

        await _db.SaveChangesAsync();

        return true;
    }

    private async Task EnsureCanActivateAccount(Guid accountUuid)
    {
        var account = await _db.Accounts
            .AsNoTracking()
            .Where(a => a.Uuid == accountUuid && a.DeletedAt == null)
            .Select(a => new { a.Uuid, a.EmployeeUuid })
            .FirstOrDefaultAsync();

        if (account is null)
            throw new ArgumentException("Cuenta no encontrada.");

        if (account.EmployeeUuid == Guid.Empty)
            return;

        var isTerminated = await _db.Terminations
            .AsNoTracking()
            .AnyAsync(t => t.EmployeeUuid == account.EmployeeUuid);

        if (isTerminated)
            throw new ArgumentException("No se puede activar la cuenta porque el colaborador fue liquidado.");
    }
}
