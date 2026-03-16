using Dominio.Enums;

namespace Aplicacion.DTOs.Employee.Overtime
{
    public class RequestOvertimeDTO
    {
        public DateOnly WorkDate { get; set; }
        public decimal? HoursRequested { get; set; }
        public string RateType { get; set; } = OvertimeRateType.Extra15;
    }
}
