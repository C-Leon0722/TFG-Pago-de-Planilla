namespace Aplicacion.DTOs.Login
{
    public class RefreshResponseDTO
    {
        public required string AccessToken { get; set; }
        public required DateTime AccessTokenExpiration { get; set; }
        public required string RefreshToken { get; set; }
    }
}
