using System.Text.Json.Serialization;

namespace Dominio.Entidades;

public partial class PayrollRun
{
    public Guid Uuid { get; set; }

    public Guid PeriodUuid { get; set; }

    public int RunNo { get; set; }

    public DateTime? ExecutedAt { get; set; }

    public string? Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public string? DeletedBy { get; set; }

    [JsonIgnore]
    public virtual ICollection<Payslip> Payslips { get; set; } = new List<Payslip>();

    [JsonIgnore]
    public virtual PayrollPeriod? PeriodUu { get; set; }
}