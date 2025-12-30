using SoftFluent.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Dominio.Entidades;

public partial class AccountToken
{
    public Guid Uuid { get; set; }

    public Guid AccountUuid { get; set; }

    [Encrypted]
    public string? RefreshToken { get; set; }

    public DateTime? RefreshTokenExpiration { get; set; }

    public int TokenVersion { get; set; } = 1;

    public string? Device { get; set; }

    public string? Ip { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    [JsonIgnore]
    public virtual Account? AccountUu { get; set; }
}