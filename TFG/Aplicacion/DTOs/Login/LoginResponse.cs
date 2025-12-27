using Microsoft.Identity.Client;

namespace Aplicacion.DTOs.Login
{
    public class LoginResponse
    {
        public required string AccessToken { get; set; }
        public required DateTime AccessTokenExpiration { get; set; }
        public required string UserName { get; set; }
        public required Guid RoleUuid { get; set; }
        public required string RoleName { get; set; }

        public required string RefreshToken { get; set; }
        public required string UserEmail { get; set; }
        public required Guid AccountUuid { get; set; }
    }
}

