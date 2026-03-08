namespace Aplicacion.DTOs.Employee.LeaveRequested
{
    public class DirectorApprovalItemDTO
    {
        public Guid RequestUuid { get; set; }
        public Guid EmployeeUuid { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string LeaveTypeName { get; set; } = string.Empty;
        public string? Reason { get; set; }
        public DateTime StartDate { get; set; }   // Cambiar de DateOnly a DateTime
        public DateTime EndDate { get; set; }     // Cambiar de DateOnly a DateTime
        public decimal TotalDays { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
    }
}
