namespace Aplicacion.DTOs.Employee
{
    public class WorkScheduleDetailDTO
    {
        public Guid Uuid { get; set; }
        public string Name { get; set; }
        public decimal WeeklyHours { get; set; }
        public TimeOnly DayStart { get; set; }
        public TimeOnly DayEnd { get; set; }
        public decimal DailyHours { get; set; }  // Calculadas automáticamente
        public string DaysOfWeek { get; set; }
        public string Notes { get; set; }
        public int RelatedContractsCount { get; set; }  // Para validación de eliminación
    }
}
