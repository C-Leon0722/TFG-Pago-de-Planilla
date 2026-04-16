using System.Text.Json.Serialization;

namespace Dominio.Entidades
{
    public class Province
    {
        public Guid Uuid { get; set; }
        public required string Name { get; set; }

        [JsonIgnore]
        public virtual ICollection<Canton> Cantons { get; set; } = new List<Canton>();
    }
}
