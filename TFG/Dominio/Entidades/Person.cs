
using System.Text.Json.Serialization;

namespace Dominio.Entidades;

public partial class Person
{
    public Guid Uuid { get; set; }

    public required string NationalId { get; set; }

    public required string FirstName { get; set; }

    public required string LastName { get; set; }

    public required string Email { get; set; }

    public string? Phone { get; set; }

    //  
    //   
    public DateOnly? DateOfBirth { get; set; }

    public string? Address { get; set; }

    public Guid? DistrictUuid { get; set; }

    public int? ValidChildrenCount { get; set; }

    public bool? SpouseCredit { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public string? DeletedBy { get; set; }

    [JsonIgnore]
    public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();

    [JsonIgnore]
    public virtual District? DistrictUu { get; set; }

    [JsonIgnore]
    public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();
}