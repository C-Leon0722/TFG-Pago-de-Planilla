using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructura.Extensions
{
    public static class ClaimExtensions
    {
        private const string AccountUuidClaim = "AccountUuid";
        private const string PersonIdClaim = "PersonId";
        private const string EmployeeUuidClaim = "EmployeeUuid";
        private const string CompanyUuidClaim = "CompanyUuid";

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

        public static Guid GetAccountCompany(this ClaimsPrincipal user) 
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));

            var value =user.FindFirst(CompanyUuidClaim)?.Value;

            if (string.IsNullOrWhiteSpace(value))
                throw new UnauthorizedAccessException("CompanyUuid no presente en el token.");

            if (!Guid.TryParse(value, out var uuidCompany))
                throw new UnauthorizedAccessException("CompanyUuid inválido.");

            return uuidCompany;
        }

        public static Guid GetEmployeeUuid(this ClaimsPrincipal user) 
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));

            var value =
                user.FindFirst(EmployeeUuidClaim)?.Value
                ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            if (string.IsNullOrWhiteSpace(value))
                throw new UnauthorizedAccessException("EmployeeUuid no presente en el token.");

            if (!Guid.TryParse(value, out var uuidAccount))
                throw new UnauthorizedAccessException("EmployeeUuid inválido.");

            return uuidAccount;
        }

        public static string GetPersonId(this ClaimsPrincipal user)
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));

            var value =
                user.FindFirst(PersonIdClaim)?.Value
                ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            if (string.IsNullOrWhiteSpace(value))
                throw new UnauthorizedAccessException("Id no presente en el token.");

            return value;
        }
    }
}
