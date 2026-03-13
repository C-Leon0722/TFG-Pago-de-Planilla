using Aplicacion.DTOs.Login;
using Aplicacion.DTOs.User;
using Infrastructura.Contexto;
using Infrastructura.Security;
using Microsoft.EntityFrameworkCore;


namespace Aplicacion.Services
{
    public class AuthService
    {
        private readonly TFGContext _db;
        private readonly JwtService _jwt;

        private const int DeviceMaxLength = 120;
        private const int IpMaxLength = 45;

        public AuthService(TFGContext db, JwtService jwt)
        {
            _db = db;
            _jwt = jwt;
        }

        public async Task<LoginResponse> Login(LoginDTO dto)
        {
            if (dto is null)
                throw new ArgumentException("Payload requerido");

            var account = await _db.Accounts
                .Include(a => a.PersonUu)
                .Include(a => a.AccountTokens)
                .Include(a => a.AccountCredential)
                .FirstOrDefaultAsync(a =>
                    a.PersonUu.Email.ToLower() == dto.Email.ToLower().Trim());

            if (account is null)
                throw new UnauthorizedAccessException("Credenciales inválidas");

            if (account.AccountCredential is null)
                throw new UnauthorizedAccessException("Credenciales inválidas");

            if (!Encript.VerifyPassword(
                dto.Password,
                account.AccountCredential.Salt,
                account.AccountCredential.Password))
                throw new UnauthorizedAccessException("Credenciales inválidas");

            if (account.Status != "ACTIVE")
                throw new UnauthorizedAccessException("Cuenta inactiva");

            if (account.AccountTokens is null)
            {
                var newToken = new Dominio.Entidades.AccountToken
                {
                    Uuid = Guid.CreateVersion7(),
                    AccountUuid = account.Uuid,
                    RefreshToken = Guid.NewGuid().ToString("N"),
                    RefreshTokenExpiration = DateTime.UtcNow,
                    TokenVersion = 1,
                    CreatedAt = DateTime.UtcNow
                };

                _db.AccountTokens.Add(newToken);
                await _db.SaveChangesAsync();

                account = await _db.Accounts
                    .Include(a => a.PersonUu)
                    .Include(a => a.AccountTokens)
                    .Include(a => a.AccountCredential)
                    .FirstOrDefaultAsync(a => a.Uuid == account.Uuid);

                if (account is null || account.AccountTokens is null)
                    throw new UnauthorizedAccessException("Credenciales inválidas");
            }

            //crear refresh token
            var refreshToken = _jwt.GenerateRefreshToken();
            var ipAddress = TruncateOrNull(dto.IpAddress, IpMaxLength);
            var userAgent = TruncateOrNull(dto.UserAgent, DeviceMaxLength);

            var affected = await _db.AccountTokens
                .Where(model => model.Uuid == account.AccountTokens.Uuid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.RefreshToken, refreshToken)
                    .SetProperty(m => m.RefreshTokenExpiration, DateTime.UtcNow.AddDays(14))
                    .SetProperty(m => m.TokenVersion, account.AccountTokens.TokenVersion + 1)
                    .SetProperty(m => m.RevokedAt, (DateTime?)null)
                    .SetProperty(m => m.Ip, ipAddress)
                    .SetProperty(m => m.Device, userAgent)
                    );
            if (affected != 1)
                throw new UnauthorizedAccessException("Credenciales inválidas");

            await _db.SaveChangesAsync();



            account = await _db.Accounts
                .Include(a => a.RoleUu)
                .Include(a => a.PersonUu)
                .Include(a => a.AccountTokens)
                .Include(a => a.AccountCredential)
                .SingleOrDefaultAsync(a =>
                    a.PersonUu.Email.ToLower() == dto.Email.ToLower().Trim());

            if (account is null || account.RoleUu is null || account.PersonUu is null || account.AccountTokens is null)
                throw new UnauthorizedAccessException("Credenciales inválidas");

            var (accessToken, expires) =
                _jwt.CreateAccessToken(account!);

            return new LoginResponse
            {
                AccessToken = accessToken,
                AccessTokenExpiration = expires,
                UserName = $"{account!.PersonUu.FirstName} {account.PersonUu.LastName}",
                RoleUuid = account.RoleUuid,
                RefreshToken = refreshToken,
                AccountUuid = account.Uuid,
                RoleName = account.RoleUu.Name,
                UserEmail = account.PersonUu.Email
            };
        }

        public async Task<RefreshResponseDTO> Refresh(string refreshToken)
        {
            var now = DateTime.UtcNow;

            var token = await _db.AccountTokens
                .Include(t => t.AccountUu)
                    .ThenInclude(a => a!.RoleUu)
                .Include(o => o.AccountUu)
                    .ThenInclude(s => s!.PersonUu)
                .Include(d => d.AccountUu)
                    .ThenInclude(de => de!.CompanyUu)
                .Include(d => d.AccountUu)
                    .ThenInclude(de => de!.AccountTokens)
                .SingleOrDefaultAsync(t =>
                    t.RefreshToken == refreshToken &&
                    t.RefreshTokenExpiration > now &&
                    t.RevokedAt == null);

            if (token is null)
                throw new UnauthorizedAccessException("Refresh token inválido");

            token.RefreshToken = _jwt.GenerateRefreshToken();
            token.RefreshTokenExpiration = now.AddDays(14);
            token.TokenVersion++;

            await _db.SaveChangesAsync();

            var (accessToken, expires) =
                _jwt.CreateAccessToken(token.AccountUu!);

            return new RefreshResponseDTO
            {
                AccessToken = accessToken,
                AccessTokenExpiration = expires,
                RefreshToken = token.RefreshToken
            };
        }

        public async Task Logout(string refreshToken)
        {
            var token = await _db.AccountTokens.SingleOrDefaultAsync(t => t.RefreshToken == refreshToken);

            if (token is null)
                return;

            token.RevokedAt = DateTime.UtcNow;
            // NO incrementar TokenVersion aquí - solo marcar como revocado
            // token.TokenVersion++; // <-- ELIMINADO

            await _db.SaveChangesAsync();
        }

        public async Task<UserBasicInformation> GetMe(string accountUuid)
        {
            var account = await _db.Accounts
                .Include(a => a.PersonUu)
                .Include(a => a.RoleUu)
                .AsNoTracking()
                .SingleOrDefaultAsync(a => a.Uuid.ToString() == accountUuid);

            if (account is null)
                throw new KeyNotFoundException("Cuenta no encontrada");

            if (account.Status != "ACTIVE")
                throw new UnauthorizedAccessException("Cuenta inactiva");

            return new UserBasicInformation
            {
                Uuid = account.Uuid,
                RoleUuid = account.RoleUuid,
                FullName = $"{account.PersonUu!.FirstName} {account.PersonUu.LastName}",
                Email = account.PersonUu.Email,
                PhoneNumber = account.PersonUu.Phone,
                RoleName = account.RoleUu!.Name
            };
        }

        private static string? TruncateOrNull(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            var trimmed = value.Trim();
            return trimmed.Length <= maxLength
                ? trimmed
                : trimmed[..maxLength];
        }
    }
}
