namespace Aplicacion.DTOs.Employee.Attendances
{
    public class TeamAttendanceItemDTO
    {
        public Guid EmployeeUuid { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public DateTime? CheckIn { get; set; }
        public DateTime? CheckOut { get; set; }
        public decimal? HoursWorked { get; set; }
        public TimeOnly? ExpectedStartTime { get; set; }
        public bool IsLate { get; set; }
        public int MinutesLate { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
