
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;


namespace TrasportistAPI.Endpoints.Security;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes
            .MapGroup("/api/auth")
            .WithTags("Auth");

        #region Login-Logout-Refresh

        // POST /api/auth/login
        group.MapPost("/login", async Task<Results<Ok<LoginResponse>, BadRequest<ProblemDetails>, ValidationProblem>> (HttpContext http, [FromBody] LoginDTO login, TransportistRegisterContext db, IConfiguration config) =>
        {

            if (login is null)
                return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["body"] = new[] { "Payload requerido." } });

            if (string.IsNullOrWhiteSpace(login.Email) || string.IsNullOrWhiteSpace(login.Password) || !PasswordValidatorService.IsValidPassword(login.Password))
                return TypedResults.BadRequest(new ProblemDetails { Title = "Faltan Datos", Detail = "Faltan el correo o la Contraseña." });

            var user = await db.Users
                .Include(u => u.RoleUu)
                .Include(u => u.UserValidationUu)
                .Include(u => u.UserTokenNavigation)
                .Include(u => u.UserDataUu)
                .Include(u => u.UserLocations)
                .SingleOrDefaultAsync(u => u.UserValidationUu!.Email.ToLower() == login.Email.ToLower().Trim());

            if (user is null || !Encript.ValidatePassword(login.Password, user.UserValidationUu!.Salt, user.UserValidationUu.Password))
                return TypedResults.BadRequest(new ProblemDetails { Title = "Datos Incorrectos", Detail = "Correo o Contraseña incorrecta." });

            if (user.Status != StatusEnums.ACTIVE.ToString())
                return TypedResults.BadRequest(new ProblemDetails { Title = "Usuario Inactivo", Detail = "Usuario inactivo. Contacte con el administrador." });


            var newRefresh = GenerateRefreshTokenJWT(config);

            user.UserTokenNavigation!.TokenVersion++;
            user.UserTokenNavigation.RefreshToken = newRefresh.refreshToken;
            user.UserTokenNavigation.RefreshTokenExpiration = newRefresh.expires;
            await db.SaveChangesAsync();

            var (AccessToken, Expiration) = GenerateJwtToken(user, config);
            var Locations = user.UserLocations.ToList();


            // HttpOnly cookie para el refresh token
            AppendRefreshCookie(http, newRefresh.refreshTokenJWT);

            return TypedResults.Ok(new LoginResponse
            {
                Success = true,
                AccessToken = AccessToken,
                AccessTokenExpiration = Expiration,
                RoleUuid = user.RoleUu!.Uuid,
                RoleName = user.RoleUu.Name,
                UserName = $"{user.UserDataUu!.Name} {user.UserDataUu.LastName}",
                UserEmail = user.UserValidationUu.Email,
                UserUuid = user.Uuid,
                Locations = Locations.Select(ul => ul.LocationUuid).ToList() ?? new List<Guid>()
            });
        })
        .WithName("Auth_Login")
        .RequireRateLimiting("login-ip-5-1m")
        .Produces<LoginResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest);

        // POST /api/auth/logout
        group.MapPost("/logout", [Authorize] async (HttpContext http, ClaimsPrincipal principal, TransportistRegisterContext db) =>
        {
            var email = principal.FindFirstValue("Email");
            if (string.IsNullOrWhiteSpace(email))
                return Results.BadRequest(new { success = false, message = "Email no disponible en el token." });

            var user = await db.Users
                .Include(u => u.UserTokenNavigation)
                .SingleOrDefaultAsync(u => u.UserValidationUu!.Email == email);

            if (user is not null)
            {
                user.UserTokenNavigation!.RefreshToken = string.Empty;
                user.UserTokenNavigation.RefreshTokenExpiration = DateTime.UtcNow.AddDays(-1);
                user.UserTokenNavigation.TokenVersion++;
                await db.SaveChangesAsync();
            }

            // borra cookie de refresh
            http.Response.Cookies.Delete("refreshToken", new CookieOptions { Path = "/" });

            return Results.Ok(new { success = true, message = "Logged out successfully" });
        })
        .RequireAuthorization()
        .RequireCors("CorsWithCredentials")
        .WithName("Auth_Logout")
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status200OK);

        // POST /api/auth/refresh-AccessToken
        group.MapPost("/refresh", async (HttpContext http, TransportistRegisterContext db, IConfiguration config) =>
        {
            if (!TryReadRefreshFromCookieJwt(http, config, out var refresh))
                return Results.Unauthorized();

            var now = DateTime.UtcNow;
            var newRefresh = GenerateRefreshTokenJWT(config);

            await using var tx = await db.Database.BeginTransactionAsync();

            // 1) Ubica al dueño del refresh vigente (proyección mínima)
            var owner = await db.Users
                .Where(u => u.UserTokenNavigation != null &&
                            u.UserTokenNavigation.RefreshToken == refresh &&
                            u.UserTokenNavigation.RefreshTokenExpiration > now)
                .Select(u => new
                {
                    UserUuid = u.Uuid,
                    TokenUuid = u.UserTokenNavigation!.Uuid
                })
                .SingleOrDefaultAsync();

            if (owner is null)
            {
                await tx.RollbackAsync();
                return Results.Unauthorized();
            }

            // 2) Rotación atómica del refresh (solo si coincide el viejo y no expiró)
            var affected = await db.UserTokens
                .Where(t => t.Uuid == owner.TokenUuid &&
                            t.RefreshToken == refresh &&
                            t.RefreshTokenExpiration > now)
                .ExecuteUpdateAsync(upd => upd
                    .SetProperty(t => t.RefreshToken, t => newRefresh.refreshToken)
                    .SetProperty(t => t.RefreshTokenExpiration, t => newRefresh.expires)
                    .SetProperty(t => t.TokenVersion, t => t.TokenVersion + 1)
                );

            if (affected == 0)
            {
                await tx.RollbackAsync();
                return Results.Unauthorized(); // otro request lo ganó o token inválido/expirado
            }

            // 3) Carga por PK para firmar el access token (evita re-depender del refresh)
            var user = await db.Users
                .AsNoTracking()
                .Include(u => u.RoleUu)
                .Include(u => u.UserDataUu)
                .Include(u => u.UserTokenNavigation)
                .Include(u => u.UserValidationUu)
                .SingleAsync(u => u.Uuid == owner.UserUuid);

            var (accessToken, expiration) = GenerateJwtToken(user, config);

            var refreshResponse = new RefreshResponseDTO { accessToken = accessToken, accessTokenExpiration = expiration };
            await tx.CommitAsync();

            // 4) Setea cookie DESPUÉS del commit
            AppendRefreshCookie(http, newRefresh.refreshTokenJWT);

            return Results.Ok(new { refreshResponse });
        })
        .WithName("Auth_Refresh")
        .RequireCors("CorsWithCredentials")
        .RequireRateLimiting("login-ip-5-1m");

        #endregion

        #region ForgotPassword - Me
        group.MapGet("/me", async Task<Results<Ok<UserBasicInformation>, UnauthorizedHttpResult, ForbidHttpResult, NotFound>> (ClaimsPrincipal principal, TransportistRegisterContext db) =>
        {
            // Intentar por UUID en claims (sub / NameIdentifier / uuid)
            var id = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? principal.FindFirstValue("sub")
                    ?? principal.FindFirstValue("uid")
                    ?? principal.FindFirstValue("uuid");

            IQueryable<User> view = db.Users.Include(u => u.UserDataUu).Include(u => u.RoleUu).Include(u => u.UserValidationUu).AsNoTracking();

            // Lookup por UUID (preferido)
            if (Guid.TryParse(id, out var uuid))
            {
                var me = await view
                    .Where(u => u.Uuid == uuid)
                    .Select(u => new UserBasicInformation
                    {
                        Uuid = u.Uuid,
                        Name = u.UserDataUu!.Name,
                        LastName = u.UserDataUu.LastName,
                        Email = u.UserValidationUu!.Email,
                        RoleUuid = u.RoleUu!.Uuid.ToString(),
                        PhoneNumber = u.UserDataUu.Phone,
                        Status = u.Status
                    })
                    .FirstOrDefaultAsync();

                if (me is null)
                    return TypedResults.NotFound();
                if (!string.Equals(me.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
                    return TypedResults.Forbid();

                return TypedResults.Ok(me);
            }

            // Fallback por Email si el token no trae UUID
            var email = principal.FindFirstValue(ClaimTypes.Email) ?? principal.FindFirstValue("Email");
            if (string.IsNullOrWhiteSpace(email))
                return TypedResults.Unauthorized();

            var meByEmail = await view
                .Where(u => u.UserValidationUu!.Email == email)
                .Select(u => new UserBasicInformation
                {
                    Uuid = u.Uuid,
                    Name = u.UserDataUu!.Name,
                    LastName = u.UserDataUu.LastName,
                    Email = u.UserValidationUu!.Email,
                    RoleUuid = u.RoleUu!.Uuid.ToString(),
                    PhoneNumber = u.UserDataUu.Phone,
                    Status = u.Status
                })
                .FirstOrDefaultAsync();

            if (meByEmail is null)
                return TypedResults.NotFound();
            if (!string.Equals(meByEmail.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
                return TypedResults.Forbid();

            return TypedResults.Ok(meByEmail);
        })
       .WithName("Auth_GetMe")
       .RequireAuthorization()
       .WithDescription("Devuelve el perfil del usuario autenticado (UserBasicInformation)")
       .Produces<UserBasicInformation>(StatusCodes.Status200OK)
       .Produces(StatusCodes.Status401Unauthorized)
       .Produces(StatusCodes.Status403Forbidden)
       .Produces(StatusCodes.Status404NotFound);

        #endregion
    }

    #region Helpers

    private static (string token, DateTime expires) GenerateJwtToken(User user, IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
    {
        new(JwtRegisteredClaimNames.Sub, user.Uuid.ToString()),
        new("Email", user.UserValidationUu!.Email),
        new(ClaimTypes.Role, user.RoleUu!.Name),
        new("roleLevel", user.RoleUu.Level.ToString()!),
        new("tokenVersion", user.UserTokenNavigation!.TokenVersion.ToString()),
        new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString()),
    };

        // Asegúrate de tener Include(u => u.UserLocations) antes de llamar este método
        var locationIds = user.UserLocations?
            .Select(ul => ul.LocationUuid.ToString())
            .Distinct()
            .ToArray() ?? Array.Empty<string>();

        foreach (var locId in locationIds)
        {
            claims.Add(new Claim("location", locId));
        }

        var seconds = double.TryParse(jwtSettings["AccessTokenDurationInSeconds"], out var m) ? m : 15;
        var expires = DateTime.UtcNow.AddSeconds(seconds);

        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: creds);

        var written = new JwtSecurityTokenHandler().WriteToken(token);
        return (written, expires);
    }

    private static string GenerateRefreshToken()
    {
        // Evita símbolos que puedan molestar a cookies/URLs
        return NanoidDotNet.Nanoid.Generate("0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ-_", 64);
    }

    private static (string refreshToken, string refreshTokenJWT, DateTime expires) GenerateRefreshTokenJWT(IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature);

        string refreshToken = GenerateRefreshToken();

        var claims = new List<Claim>
        {
            new("refreshToken", refreshToken),
            new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString())
        };

        var expires = DateTime.UtcNow.AddDays(14);

        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: creds);

        return (refreshToken, new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    private static bool TryReadRefreshFromCookieJwt(HttpContext http, IConfiguration config, out string refreshToken)
    {
        refreshToken = string.Empty;

        var jwt = http.Request.Cookies["refreshToken"];
        if (string.IsNullOrWhiteSpace(jwt))
            return false;

        var jwtSection = config.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSection["SecretKey"]!));

        var parameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key,
            ValidateIssuer = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtSection["Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            RequireSignedTokens = true
        };

        var handler = new JwtSecurityTokenHandler();
        try
        {
            var principal = handler.ValidateToken(jwt, parameters, out _);
            refreshToken = principal.FindFirstValue("refreshToken")!;
            return !string.IsNullOrEmpty(refreshToken);
        }
        catch
        {
            return false;
        }
    }

    #region Cookies

    /// <summary>
    /// Configuracion de las cookies
    /// </summary>
    /// <param name="env"></param>
    /// <returns></returns>
    private static void AppendRefreshCookie(HttpContext http, string value)
    {
        var req = http.Request;
        bool crossSite = IsCrossSite(req);
        bool https = req.IsHttps;

        // Vida del cookie (GMT, como exige el header)
        var expiresRfc = DateTime.UtcNow.AddDays(14).ToUniversalTime().ToString("R");

        if (crossSite)
        {
            // Reglas de navegador:
            // - SameSite=None requiere Secure
            // - 3rd-party en Chrome: usar Partitioned (CHIPS)
            if (!https)
            {
                // No se guardará: 3rd-party + HTTP está bloqueado por los navegadores modernos.
                // Sube ambos (front y API) a HTTPS (dev tunnels o dev-cert).
                Console.WriteLine("[Cookie] Bloqueado: cross-site sobre HTTP requiere HTTPS (Secure).");
                return;
            }

            // Set-Cookie manual con CHIPS
            var setCookie =
                $"refreshToken={value}; " +
                $"Path=/; " +
                $"HttpOnly; " +
                $"SameSite=none; " +
                $"Secure; " +
                $"Partitioned; " +
                $"Expires={expiresRfc}";



            http.Response.Headers.Append("Set-Cookie", setCookie);
        }
        else
        {
            // Same-site: basta con Cookies.Append
            http.Response.Cookies.Append("refreshToken", value, new CookieOptions
            {
                HttpOnly = true,
                Secure = https,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.Parse(expiresRfc),
                Path = "/",
                IsEssential = true
            });
        }
    }


    private static bool IsCrossSite(HttpRequest req)
    {
        // 1) Si el navegador lo dice, créelo
        if (req.Headers.TryGetValue("Sec-Fetch-Site", out var sfs))
        {
            var v = sfs.ToString();
            if (v.Equals("cross-site", StringComparison.OrdinalIgnoreCase))
                return true;
            if (v.Equals("same-site", StringComparison.OrdinalIgnoreCase) ||
                v.Equals("same-origin", StringComparison.OrdinalIgnoreCase) ||
                v.Equals("none", StringComparison.OrdinalIgnoreCase))
                return false;
            // si llega otro valor raro, seguimos calculando
        }

        // 2) Usa Origin si existe; si no, asume same-site (p.ej. Postman no manda Origin)
        if (!req.Headers.TryGetValue("Origin", out var originVals) || string.IsNullOrWhiteSpace(originVals))
            return false;

        if (!Uri.TryCreate(originVals.ToString(), UriKind.Absolute, out var origin))
            return true; // si no se puede parsear, sé conservador

        // === Schemeful Same-Site: si el esquema cambia, es cross-site
        var sameScheme = string.Equals(origin.Scheme, req.Scheme, StringComparison.OrdinalIgnoreCase);
        if (!sameScheme)
            return true;

        var reqHost = req.Host.Host;
        var originHost = origin.Host;

        // Localhost/IPv4/IPv6: si host exacto coincide -> same-site (puerto NO importa para same-site)
        if (HostsEqual(reqHost, originHost))
            return false;

        // 3) Compara por registrable domain (eTLD+1) — aproximado pero suficiente para dev:
        var siteA = GetRegistrableDomain(reqHost);
        var siteB = GetRegistrableDomain(originHost);
        return !siteA.Equals(siteB, StringComparison.OrdinalIgnoreCase);
    }

    private static bool HostsEqual(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            return true;

        // IPv6 puede venir con o sin corchetes en algunos proxies; quita corchetes
        a = a.Trim('[', ']');
        b = b.Trim('[', ']');

        // Si ambos son IPs, compara por IP
        if (System.Net.IPAddress.TryParse(a, out var ipA) && System.Net.IPAddress.TryParse(b, out var ipB))
            return ipA.Equals(ipB);

        return false;
    }

    // Aproximación a eTLD+1 (suficiente para: *.devtunnels.ms, *.example.com, *.co.cr).
    // Si necesitas exactitud total, usa PSL, pero para dev es más que suficiente.
    private static string GetRegistrableDomain(string host)
    {
        host = host.Trim('.').ToLowerInvariant();

        // localhost / IP => se trata como host entero
        if (host == "localhost" || System.Net.IPAddress.TryParse(host, out _))
            return host;

        var parts = host.Split('.');
        if (parts.Length <= 2)
            return host;

        // Maneja TLD compuestos más comunes
        // Agrega los que uses en dev/prod (ej: "co.uk", "com.ar", "co.cr")
        var tld2 = string.Join('.', parts[^2], parts[^1]);  // ejemplo: devtunnels.ms
        var tld3 = string.Join('.', parts[^3], parts[^2], parts[^1]); // ejemplo: co.uk

        // Algunos TLDs compuestos frecuentes
        var commonCompoundTlds = new HashSet<string>
        {
            "co.uk", "ac.uk", "gov.uk",
            "com.au", "com.br", "com.ar",
            "co.cr"
        };

        if (commonCompoundTlds.Contains(tld3))
            return string.Join('.', parts[^4], tld3); // ej: ejemplo.co.uk

        // por defecto, eTLD+1 = últimas 2 etiquetas
        return tld2;
    }

    #endregion

    #endregion
}