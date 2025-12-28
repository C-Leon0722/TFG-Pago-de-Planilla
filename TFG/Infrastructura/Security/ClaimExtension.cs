using Microsoft.IdentityModel.JsonWebTokens;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace Infrastructura.Extensions
{
    public static class ClaimExtensions
    {
        private const string AccountUuidClaim = "AccountUuid";
        private const string PersonIdClaim = "PersonId";

        /// <summary>
        /// Obtiene el UUID del Account desde el JWT.
        /// Lanza excepción si no existe o es inválido.
        /// </summary>
        public static Guid GetAccountUuid(this ClaimsPrincipal user)
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));

            var value =
                user.FindFirst(AccountUuidClaim)?.Value
                ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            if (string.IsNullOrWhiteSpace(value))
                throw new UnauthorizedAccessException("AccountUuid no presente en el token.");

            if (!Guid.TryParse(value, out var uuid))
                throw new UnauthorizedAccessException("AccountUuid inválido.");

            return uuid;
        }

        public static Guid GetPersonId(this ClaimsPrincipal user)
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));

            var value =
                user.FindFirst(PersonIdClaim)?.Value
                ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            if (string.IsNullOrWhiteSpace(value))
                throw new UnauthorizedAccessException("Id no presente en el token.");

            if (!Guid.TryParse(value, out var id))
                throw new UnauthorizedAccessException("id inválido.");

            return id;
        }
    }
}
