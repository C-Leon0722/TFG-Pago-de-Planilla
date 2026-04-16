using Dominio.Entidades;


namespace Aplicacion.DTOs.User
{
    public class UpsertPersonDTO
    {
        public required string NationalId { get; set; }

        public required string FirstName { get; set; }

        public required string LastName { get; set; }

        public required string Email { get; set; }

        public string? Phone { get; set; }

        public DateOnly DateOfBirth { get; set; }

        public string? Address { get; set; }

        public Guid? DistrictUuid { get; set; }

        public int? ValidChildrenCount { get; set; }

        public bool? SpouseCredit { get; set; }
    }
}
