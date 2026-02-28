using Aplicacion.DTOs.Security;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.UseCases;

public class SecurityUseCase
{
    private readonly TFGContext _db;

    public SecurityUseCase(TFGContext db)
    {
        _db = db;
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

    public async Task<bool> ToggleAccountStatusAsync(Guid accountUuid, string newStatus)
    {
        if (string.IsNullOrWhiteSpace(newStatus) || (newStatus != "ACTIVE" && newStatus != "INACTIVE"))
            throw new ArgumentException("Estado inválido");

        var affected = await _db.Accounts
            .Where(a => a.Uuid == accountUuid && a.DeletedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Status, newStatus)
                .SetProperty(a => a.UpdatedAt, DateTime.UtcNow));

        return affected == 1;
    }

    public async Task<bool> DeactivateAccountAsync(Guid accountUuid)
    {
        var affected = await _db.Accounts
            .Where(a => a.Uuid == accountUuid && a.DeletedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Status, "INACTIVE")
                .SetProperty(a => a.UpdatedAt, DateTime.UtcNow));

        return affected == 1;
    }

    public async Task<bool> ActivateAccountAsync(Guid accountUuid)
    {
        var affected = await _db.Accounts
            .Where(a => a.Uuid == accountUuid && a.DeletedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Status, "ACTIVE")
                .SetProperty(a => a.UpdatedAt, DateTime.UtcNow));

        return affected == 1;
    }
}
