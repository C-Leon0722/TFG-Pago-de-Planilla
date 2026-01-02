using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Aplicacion.UseCases
{
    public class AttendanceUseCase
    {
        private readonly TFGContext _db;

        public AttendanceUseCase(TFGContext db)
        {
            _db = db;
        }

        // 🔹 CHECK-IN
        public async Task<bool> CheckIn(Guid employeeUuid, string source = "WEB")
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var employeeActive = await _db.Employees
                .AnyAsync(e =>
                    e.Uuid == employeeUuid &&
                    e.Status == EntitiesStatus.Active &&
                    e.DeletedAt == null);

            if (!employeeActive)
                return false;

            var exists = await _db.Attendances
                .AnyAsync(a =>
                    a.EmployeeUuid == employeeUuid &&
                    a.WorkDate == today &&
                    a.DeletedAt == null &&
                    a.CheckOut == null);

            if (exists)
                return false;

            var attendance = new Attendance
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = employeeUuid,
                WorkDate = today,
                CheckIn = DateTime.UtcNow,
                Source = source,
                CreatedAt = DateTime.UtcNow
            };

            _db.Attendances.Add(attendance);
            await _db.SaveChangesAsync();

            return true;
        }

        // 🔹 CHECK-OUT
        public async Task<bool> CheckOut(Guid employeeUuid)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var attendance = await _db.Attendances
                .Where(a =>
                    a.EmployeeUuid == employeeUuid &&
                    a.WorkDate == today &&
                    a.DeletedAt == null &&
                    a.CheckOut == null)
                .FirstOrDefaultAsync();

            if (attendance is null || attendance.CheckIn is null)
                return false;

            var checkout = DateTime.UtcNow;

            var hours = (decimal)(checkout - attendance.CheckIn.Value).TotalHours;

            attendance.CheckOut = checkout;
            attendance.HoursWorked = Math.Round(hours, 2);
            attendance.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return true;
        }

        // 🔹 CONSULTA POR EMPLEADO
        public async Task<List<Attendance>> GetByEmployee(Guid employeeUuid)
        {
            return await _db.Attendances
                .AsNoTracking()
                .Where(a =>
                    a.EmployeeUuid == employeeUuid &&
                    a.DeletedAt == null)
                .OrderByDescending(a => a.WorkDate)
                .ToListAsync();
        }

        // 🔹 CONSULTA POR RANGO
        public async Task<List<Attendance>> GetByRange(DateOnly from, DateOnly to)
        {
            return await _db.Attendances
                .AsNoTracking()
                .Where(a =>
                    a.WorkDate >= from &&
                    a.WorkDate <= to &&
                    a.DeletedAt == null)
                .OrderBy(a => a.WorkDate)
                .ToListAsync();
        }
    }
}
