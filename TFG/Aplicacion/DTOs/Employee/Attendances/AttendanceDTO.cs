using Aplicacion.Services;
using Dominio.Entidades;
using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.DTOs.Employee.Attendances
{
    public class AttendanceDTO
    {
        public Guid Uuid { get; set; }
        public Guid EmployeeUuid { get; set; }
        public DateOnly WorkDate { get; set; }
        public DateTime? CheckIn { get; set; }
        public DateTime? CheckOut { get; set; }
        public decimal? HoursWorked { get; set; }
        public string? Status { get; set; }
        public TimeOnly? ExpectedStartTime { get; set; }
        public TimeOnly? ExpectedEndTime { get; set; }
        public bool IsLate { get; set; }
        public int MinutesLate { get; set; }
        public bool IsScheduledWorkDay { get; set; } = true;
        public bool IsOvertime { get; set; }
    }

   
    //public static class AttendanceDTOExtensions
    //{
    //    public static AttendanceDTO? ToDTO(this Attendance attendance)
    //    {
    //        if (attendance == null) return null;
    //        return new AttendanceDTO
    //        {
    //            Uuid = attendance.Uuid,
    //            EmployeeUuid = attendance.EmployeeUuid,
    //            WorkDate = attendance.WorkDate,
    //            CheckIn = TimeZoneConverterService.ToCostaRicaTime(attendance.CheckIn),
    //            CheckOut = TimeZoneConverterService.ToCostaRicaTime(attendance.CheckOut),
    //            HoursWorked = attendance.HoursWorked,
    //            Source = attendance.Source
    //        };
    //    }
    //}
}
