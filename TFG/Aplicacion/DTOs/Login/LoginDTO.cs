using System.Text.Json.Serialization;

namespace Aplicacion.DTOs.Login
{
    public class LoginDTO
    {
        public required string Email { get; set; }
        public required string Password { get; set; }

        [JsonIgnore]
        public string? IpAddress { get; set; }

        [JsonIgnore]
        public string? UserAgent { get; set; }
    }
}
