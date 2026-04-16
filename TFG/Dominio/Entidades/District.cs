using System.Text.Json.Serialization;

namespace Dominio.Entidades
{
    public class District
    {
        public Guid Uuid { get; set; }
        public required string Name { get; set; }
        public Guid CantonUuid { get; set; }

        [JsonIgnore]
        public virtual Canton? Canton { get; set; }

        [JsonIgnore]
        public virtual ICollection<Person> People { get; set; } = new List<Person>();
    }
}
