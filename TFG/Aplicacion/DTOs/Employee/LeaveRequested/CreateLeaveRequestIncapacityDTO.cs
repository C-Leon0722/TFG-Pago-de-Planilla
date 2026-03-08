namespace Aplicacion.DTOs.Employee.LeaveRequested
{
    public class CreateLeaveRequestIncapacityDTO
    {
        public Guid LeaveTypeUuid { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? Reason { get; set; }
        public List<CreateLeaveAttachmentDTO> Attachments { get; set; } = [];
    }
}
