namespace Aplicacion.DTOs.Login
{
    public class LoginDTO
    {
        public required string Email { get; set; }
        public required string Password { get; set; }

        public required string IpAddress { get; set; }

        public required string UserAgent { get; set; }
    }
}
