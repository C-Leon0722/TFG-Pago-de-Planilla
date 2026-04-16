using System.Text.Json.Serialization;

namespace Dominio.Entidades
{
    public class Canton
    {
        public Guid Uuid { get; set; }
        public required string Name { get; set; }
        public Guid ProvinceUuid { get; set; }

        [JsonIgnore]
        public virtual Province? Province { get; set; }

        [JsonIgnore]
        public virtual ICollection<District> Districts { get; set; } = new List<District>();
    }
}
