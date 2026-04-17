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
        private static readonly TimeZoneInfo BusinessTimeZone = ResolveBusinessTimeZone();

        public AttendanceUseCase(TFGContext db)
        {
            _db = db;
        }

        // 🔹 CHECK-IN
        public async Task<bool> CheckIn(Guid employeeUuid, string source = "WEB")
        {
            var today = GetBusinessToday();

            var employeeActive = await _db.Employees
                .AnyAsync(e =>
                    e.Uuid == employeeUuid &&
                    e.Status == EntitiesStatus.Active &&
                    e.DeletedAt == null);

            if (!employeeActive)
                return false;

            var todayAttendanceExists = await _db.Attendances
                .AnyAsync(a =>
                    a.EmployeeUuid == employeeUuid &&
                    a.WorkDate == today &&
                    a.DeletedAt == null);

            if (todayAttendanceExists)
                return true;

            var activeContract = await _db.EmploymentContracts
                .AsNoTracking()
                .Include(c => c.WorkScheduleUu)
                .Where(c =>
                    c.EmployeeUuid == employeeUuid &&
                    c.DeletedAt == null &&
                    c.StartDate <= today &&
                    (c.EndDate == null || c.EndDate >= today))
                .OrderByDescending(c => c.StartDate)
                .FirstOrDefaultAsync();

            var expectedStart = activeContract?.WorkScheduleUu?.DayStart;
            if (expectedStart.HasValue)
            {
                var nowLocal = ToBusinessLocalTime(DateTime.UtcNow);
                var earliestAllowed = nowLocal.Date + expectedStart.Value.ToTimeSpan() - TimeSpan.FromMinutes(15);

                if (nowLocal < earliestAllowed)
                    return false;
            }

            var attendance = new Attendance
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = employeeUuid,
                WorkDate = today,
                CheckIn = DateTime.UtcNow,
                Status = source,
                CreatedAt = DateTime.UtcNow
            };

            _db.Attendances.Add(attendance);
            await _db.SaveChangesAsync();

            return true;
        }

        // 🔹 CHECK-OUT
        public async Task<bool> CheckOut(Guid employeeUuid)
        {
            var today = GetBusinessToday();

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
            var checkInUtc = NormalizeAsUtc(attendance.CheckIn.Value);
            var hours = (decimal)(checkout - checkInUtc).TotalHours;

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
            var today = GetBusinessToday();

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

            var contracts = await _db.EmploymentContracts
                .AsNoTracking()
                .Include(c => c.WorkScheduleUu)
                .Where(c =>
                    employeeUuids.Contains(c.EmployeeUuid) &&
                    c.DeletedAt == null &&
                    c.StartDate <= today &&
                    (c.EndDate == null || c.EndDate >= today))
                .OrderByDescending(c => c.StartDate)
                .ToListAsync();

            var attendancesByEmployee = attendances.ToDictionary(a => a.EmployeeUuid, a => a);
            var scheduleByEmployee = contracts
                .GroupBy(c => c.EmployeeUuid)
                .ToDictionary(g => g.Key, g => (DayStart: g.First().WorkScheduleUu?.DayStart, DayEnd: g.First().WorkScheduleUu?.DayEnd, DaysOfWeek: g.First().WorkScheduleUu?.DaysOfWeek));

            var result = employees
                .Select(e =>
                {
                    attendancesByEmployee.TryGetValue(e.Uuid, out var attendance);
                    scheduleByEmployee.TryGetValue(e.Uuid, out var schedule);
                    var expectedStartTime = schedule.DayStart;
                    var expectedEndTime = schedule.DayEnd;
                    var daysOfWeek = schedule.DaysOfWeek;

                    var normalizedCheckIn = attendance?.CheckIn.HasValue == true
                        ? NormalizeAsUtc(attendance.CheckIn.Value)
                        : (DateTime?)null;
                    var normalizedCheckOut = attendance?.CheckOut.HasValue == true
                        ? NormalizeAsUtc(attendance.CheckOut.Value)
                        : (DateTime?)null;

                    var isScheduledDay = IsScheduledDay(today.DayOfWeek, daysOfWeek);
                    var (isLate, minutesLate) = CalculateLate(normalizedCheckIn, expectedStartTime, daysOfWeek);
                    var isOvertime = IsOvertimeCheck(normalizedCheckOut, today, expectedEndTime);

                    string status;
                    if (attendance is null)
                    {
                        status = "Sin marca";
                    }
                    else if (!attendance.CheckOut.HasValue)
                    {
                        status = isLate ? "Tardía" : "A tiempo";
                    }
                    else if (!isScheduledDay)
                    {
                        status = "Tiempo Extra";
                    }
                    else if (isLate)
                    {
                        status = "Tardía";
                    }
                    else if (isOvertime)
                    {
                        status = "Tiempo Extra";
                    }
                    else
                    {
                        status = "Completo";
                    }

                    return new TeamAttendanceItemDTO
                    {
                        EmployeeUuid = e.Uuid,
                        EmployeeName = $"{e.PersonUu.FirstName} {e.PersonUu.LastName}",
                        DepartmentName = e.DepartmentUu?.Name ?? "Sin departamento",
                        CheckIn = normalizedCheckIn,
                        CheckOut = normalizedCheckOut,
                        HoursWorked = attendance?.HoursWorked,
                        ExpectedStartTime = expectedStartTime,
                        IsLate = isLate,
                        MinutesLate = minutesLate,
                        Status = status
                    };
                })
                .OrderBy(x => x.EmployeeName)
                .ToList();

            return result;
        }

        // 🔹 CONSULTA POR EMPLEADO
        public async Task<List<AttendanceDTO>> GetByEmployee(Guid employeeUuid)
        {
            var attendances = await _db.Attendances
                .AsNoTracking()
                .Where(a =>
                    a.EmployeeUuid == employeeUuid &&
                    a.DeletedAt == null)
                .OrderByDescending(a => a.WorkDate)
                .ToListAsync();

            if (!attendances.Any())
                return [];

            var fromDate = attendances.Min(a => a.WorkDate);
            var toDate = attendances.Max(a => a.WorkDate);

            var contracts = await _db.EmploymentContracts
                .AsNoTracking()
                .Include(c => c.WorkScheduleUu)
                .Where(c =>
                    c.EmployeeUuid == employeeUuid &&
                    c.DeletedAt == null &&
                    c.StartDate <= toDate &&
                    (c.EndDate == null || c.EndDate >= fromDate))
                .OrderByDescending(c => c.StartDate)
                .ToListAsync();

            return attendances
                .Select(a =>
                {
                    var matchingContract = contracts
                        .Where(c => c.StartDate <= a.WorkDate && (c.EndDate == null || c.EndDate >= a.WorkDate))
                        .OrderByDescending(c => c.StartDate)
                        .FirstOrDefault();

                    var expected = matchingContract?.WorkScheduleUu != null ? (TimeOnly?)matchingContract.WorkScheduleUu.DayStart : null;
                    var expectedEnd = matchingContract?.WorkScheduleUu != null ? (TimeOnly?)matchingContract.WorkScheduleUu.DayEnd : null;
                    var daysOfWeek = matchingContract?.WorkScheduleUu?.DaysOfWeek;

                    var normalizedCheckIn = a.CheckIn.HasValue ? NormalizeAsUtc(a.CheckIn.Value) : (DateTime?)null;
                    var normalizedCheckOut = a.CheckOut.HasValue ? NormalizeAsUtc(a.CheckOut.Value) : (DateTime?)null;

                    var isScheduledDay = IsScheduledDay(a.WorkDate.DayOfWeek, daysOfWeek);
                    var (isLate, minutesLate) = CalculateLate(normalizedCheckIn, expected, daysOfWeek);
                    var isOvertime = IsOvertimeCheck(normalizedCheckOut, a.WorkDate, expectedEnd);

                    return new AttendanceDTO
                    {
                        Uuid = a.Uuid,
                        EmployeeUuid = a.EmployeeUuid,
                        WorkDate = a.WorkDate,
                        CheckIn = normalizedCheckIn,
                        CheckOut = normalizedCheckOut,
                        HoursWorked = a.HoursWorked,
                        Status = a.Status,
                        ExpectedStartTime = expected,
                        ExpectedEndTime = expectedEnd,
                        IsLate = isLate,
                        MinutesLate = minutesLate,
                        IsScheduledWorkDay = isScheduledDay,
                        IsOvertime = isOvertime
                    };
                })
                .ToList();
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

        private static (bool IsLate, int MinutesLate) CalculateLate(DateTime? checkIn, TimeOnly? expectedStart, string? daysOfWeek = null)
        {
            if (!checkIn.HasValue || !expectedStart.HasValue)
                return (false, 0);

            var localCheckIn = ToBusinessLocalTime(checkIn.Value);

            if (!IsScheduledDay(localCheckIn.DayOfWeek, daysOfWeek))
                return (false, 0);

            var expectedDateTime = localCheckIn.Date + expectedStart.Value.ToTimeSpan();
            var delay = localCheckIn - expectedDateTime;

            if (delay < TimeSpan.FromMinutes(5))
                return (false, 0);

            return (true, (int)Math.Round(delay.TotalMinutes));
        }

        private static bool IsScheduledDay(DayOfWeek day, string? daysOfWeek)
        {
            if (string.IsNullOrWhiteSpace(daysOfWeek))
                return day is not DayOfWeek.Saturday and not DayOfWeek.Sunday;

            var workDays = ParseWorkDays(daysOfWeek);
            return workDays.Contains(day);
        }

        private static bool IsOvertimeCheck(DateTime? checkOut, DateOnly workDate, TimeOnly? expectedEnd)
        {
            if (!checkOut.HasValue || !expectedEnd.HasValue)
                return false;

            var localCheckOut = ToBusinessLocalTime(checkOut.Value);
            var expectedEndDateTime = workDate.ToDateTime(expectedEnd.Value);
            return (localCheckOut - expectedEndDateTime).TotalMinutes >= 30;
        }

        private static HashSet<DayOfWeek> ParseWorkDays(string? daysOfWeek)
        {
            var result = new HashSet<DayOfWeek>();
            if (string.IsNullOrWhiteSpace(daysOfWeek))
                return result;

            var days = daysOfWeek.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var day in days)
            {
                var normalized = day.ToUpperInvariant();
                var dayOfWeek = normalized switch
                {
                    "L" or "LU" or "LUN" or "LUNES" => DayOfWeek.Monday,
                    "MA" or "MAR" or "MARTES" => DayOfWeek.Tuesday,
                    "MI" or "MIE" or "MIÉRCOLES" or "MIERCOLES" => DayOfWeek.Wednesday,
                    "J" or "JU" or "JUE" or "JUEVES" => DayOfWeek.Thursday,
                    "V" or "VI" or "VIE" or "VIERNES" => DayOfWeek.Friday,
                    "S" or "SA" or "SÁB" or "SAB" or "SÁBADO" or "SABADO" => DayOfWeek.Saturday,
                    "D" or "DO" or "DOM" or "DOMINGO" => DayOfWeek.Sunday,
                    _ => (DayOfWeek?)null
                };
                if (dayOfWeek.HasValue)
                    result.Add(dayOfWeek.Value);
            }
            return result;
        }

        private static bool IsWeekend(DateOnly date)
        {
            var day = date.DayOfWeek;
            return day is DayOfWeek.Saturday or DayOfWeek.Sunday;
        }

        private static DateOnly GetBusinessToday() => DateOnly.FromDateTime(ToBusinessLocalTime(DateTime.UtcNow));

        private static DateTime NormalizeAsUtc(DateTime value)
        {
            if (value.Kind == DateTimeKind.Utc)
                return value;

            if (value.Kind == DateTimeKind.Local)
                return value.ToUniversalTime();

            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        private static DateTime ToBusinessLocalTime(DateTime value)
        {
            var utc = NormalizeAsUtc(value);
            return TimeZoneInfo.ConvertTimeFromUtc(utc, BusinessTimeZone);
        }

        private static TimeZoneInfo ResolveBusinessTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Central America Standard Time");
            }
            catch
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");
                }
                catch
                {
                    return TimeZoneInfo.Utc;
                }
            }
        }
    }
}
