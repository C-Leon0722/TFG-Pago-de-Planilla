namespace Aplicacion.DTOs.Payrolls
{
    public class AddManualBonusDTO
    {
        public decimal Amount { get; set; }
        public decimal Units { get; set; } = 1m;
    }
}
