namespace Aplicacion.DTOs.Payrolls
{
    public class PayslipListItemDTO
    {
        public Guid Uuid { get; set; }
        public DateTime CreatedAt { get; set; }
        public decimal GrossEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay => GrossEarnings - TotalDeductions;
    }
}
