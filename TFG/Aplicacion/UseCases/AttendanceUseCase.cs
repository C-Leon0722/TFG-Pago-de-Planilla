using Aplicacion.DTOs.Employee.Attendances;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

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

        public async Task<bool> DirectorCheckIn(Guid directorEmployeeUuid, Guid targetEmployeeUuid)
        {
            var canManage = await CanDirectorManageEmployee(directorEmployeeUuid, targetEmployeeUuid);
            if (!canManage)
            {
                return false;
            }

            return await CheckIn(targetEmployeeUuid, "DIRECTOR");
        }

        public async Task<bool> DirectorCheckOut(Guid directorEmployeeUuid, Guid targetEmployeeUuid)
        {
            var canManage = await CanDirectorManageEmployee(directorEmployeeUuid, targetEmployeeUuid);
            if (!canManage)
            {
                return false;
            }

            return await CheckOut(targetEmployeeUuid);
        }

        public async Task<List<TeamAttendanceItemDTO>> GetDirectorTeamToday(Guid directorEmployeeUuid)
        {
            var directorAccount = await _db.Accounts
                .AsNoTracking()
                .Include(a => a.RoleUu)
                .Include(a => a.EmployeeUu)
                .FirstOrDefaultAsync(a => a.EmployeeUuid == directorEmployeeUuid && a.DeletedAt == null);

            if (directorAccount is null ||
                !string.Equals(directorAccount.RoleUu.Name, "Director", StringComparison.OrdinalIgnoreCase))
            {
                return [];
            }

            var directorDepartmentUuid = directorAccount.EmployeeUu.DepartmentUuid;
            var directorCompanyUuid = directorAccount.EmployeeUu.CompanyUuid;
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var employeesQuery = _db.Employees
                .AsNoTracking()
                .Include(e => e.PersonUu)
                .Include(e => e.DepartmentUu)
                .Where(e => e.DeletedAt == null && e.Status == EntitiesStatus.Active)
                .Where(e => e.Uuid != directorEmployeeUuid);

            if (directorDepartmentUuid.HasValue)
            {
                employeesQuery = employeesQuery.Where(e => e.DepartmentUuid == directorDepartmentUuid.Value);
            }
            else
            {
                employeesQuery = employeesQuery.Where(e => e.CompanyUuid == directorCompanyUuid);
            }

            var employees = await employeesQuery.ToListAsync();
            var employeeUuids = employees.Select(e => e.Uuid).ToList();

            var attendances = await _db.Attendances
                .AsNoTracking()
                .Where(a => employeeUuids.Contains(a.EmployeeUuid) && a.WorkDate == today && a.DeletedAt == null)
                .ToListAsync();

            var attendancesByEmployee = attendances.ToDictionary(a => a.EmployeeUuid, a => a);

            var result = employees
                .Select(e =>
                {
                    attendancesByEmployee.TryGetValue(e.Uuid, out var attendance);
                    return new TeamAttendanceItemDTO
                    {
                        EmployeeUuid = e.Uuid,
                        EmployeeName = $"{e.PersonUu.FirstName} {e.PersonUu.LastName}",
                        DepartmentName = e.DepartmentUu?.Name ?? "Sin departamento",
                        CheckIn = attendance?.CheckIn,
                        CheckOut = attendance?.CheckOut,
                        HoursWorked = attendance?.HoursWorked,
                        Status = attendance is null
                            ? "Sin marca"
                            : attendance.CheckOut.HasValue
                                ? "Completo"
                                : "Incompleto"
                    };
                })
                .OrderBy(x => x.EmployeeName)
                .ToList();

            return result;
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

        private async Task<bool> CanDirectorManageEmployee(Guid directorEmployeeUuid, Guid targetEmployeeUuid)
        {
            var directorAccount = await _db.Accounts
                .AsNoTracking()
                .Include(a => a.RoleUu)
                .Include(a => a.EmployeeUu)
                .FirstOrDefaultAsync(a => a.EmployeeUuid == directorEmployeeUuid && a.DeletedAt == null);

            if (directorAccount is null ||
                !string.Equals(directorAccount.RoleUu.Name, "Director", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var targetEmployee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.Uuid == targetEmployeeUuid &&
                    e.DeletedAt == null &&
                    e.Status == EntitiesStatus.Active);

            if (targetEmployee is null)
            {
                return false;
            }

            if (targetEmployee.Uuid == directorEmployeeUuid)
            {
                return false;
            }

            if (directorAccount.EmployeeUu.DepartmentUuid.HasValue)
            {
                return targetEmployee.DepartmentUuid == directorAccount.EmployeeUu.DepartmentUuid;
            }

            return targetEmployee.CompanyUuid == directorAccount.EmployeeUu.CompanyUuid;
        }
    }
}
