using Dominio.Entidades;


namespace Aplicacion.DTOs.User
{
    public class UpsertPersonDTO
    {
        public Guid Uuid { get; set; } = Guid.CreateVersion7();

        public required string NationalId { get; set; }

        public required string FirstName { get; set; }

        public required string LastName { get; set; }

        public required string Email { get; set; }

        public string? Phone { get; set; }
    }
}
