namespace FrontendTFG.DTOs.LeaveRequests;

public class CreateLeaveRequestDTO
{
    public Guid LeaveTypeUuid { get; set; }
    public DateTime StartDate { get; set; }      // Cambiar a DateTime
    public DateTime EndDate { get; set; }        // Cambiar a DateTime
    public decimal? HoursRequested { get; set; } // Agregar para permisos en horas
    public string? Reason { get; set; }
}
