using Aplicacion.DTOs.Reports;
using Aplicacion.Services;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.UseCases;

public class ReportUseCase
{
    private readonly TFGContext _db;
    private readonly IPayrollRuntimeSettingsService _runtimeSettingsService;
    private static readonly TimeZoneInfo BusinessTimeZone = ResolveBusinessTimeZone();

    public ReportUseCase(TFGContext db, IPayrollRuntimeSettingsService runtimeSettingsService)
    {
        _db = db;
        _runtimeSettingsService = runtimeSettingsService;
    }

    public async Task<List<AttendanceReportItemDTO>> GetAttendanceReportAsync(
        Guid companyUuid,
        DateOnly fromDate,
        DateOnly toDate,
        Guid? departmentUuid = null,
        Guid? employeeUuid = null)
    {
        var employeesQuery = _db.Employees
            .AsNoTracking()
            .Include(e => e.PersonUu)
            .Include(e => e.DepartmentUu)
            .Where(e => e.CompanyUuid == companyUuid && 
                       e.DeletedAt == null &&
                       e.PersonUu.Email != "admin@kaiconstrucciones.cr");

        if (departmentUuid.HasValue && departmentUuid.Value != Guid.Empty)
            employeesQuery = employeesQuery.Where(e => e.DepartmentUuid == departmentUuid.Value);

        if (employeeUuid.HasValue && employeeUuid.Value != Guid.Empty)
            employeesQuery = employeesQuery.Where(e => e.Uuid == employeeUuid.Value);

        var employees = await employeesQuery.ToListAsync();
        if (!employees.Any())
            return [];

        var employeeIds = employees.Select(e => e.Uuid).ToList();

        var attendances = await _db.Attendances
            .AsNoTracking()
            .Where(a => employeeIds.Contains(a.EmployeeUuid) && a.DeletedAt == null)
            .Where(a => a.WorkDate >= fromDate && a.WorkDate <= toDate)
            .ToListAsync();

        var approvedLeaves = await _db.LeaveRequests
            .AsNoTracking()
            .Include(lr => lr.LeaveTypeUu)
            .Where(lr => employeeIds.Contains(lr.EmployeeUuid) && lr.DeletedAt == null && lr.Status == "APPROVED")
            .Where(lr => lr.StartDate <= toDate.ToDateTime(TimeOnly.MaxValue) && lr.EndDate >= fromDate.ToDateTime(TimeOnly.MinValue))
            .Select(lr => new
            {
                lr.EmployeeUuid,
                lr.StartDate,
                lr.EndDate,
                LeaveLabel = lr.LeaveTypeUu.Code == "VAC"
                    ? "Vacaciones"
                    : lr.LeaveTypeUu.Code == "INC"
                        ? "Incapacidad"
                        : "Permiso"
            })
            .ToListAsync();

        var contracts = await _db.EmploymentContracts
            .AsNoTracking()
            .Include(c => c.WorkScheduleUu)
            .Where(c => employeeIds.Contains(c.EmployeeUuid) && c.DeletedAt == null)
            .Where(c => c.StartDate <= toDate && (c.EndDate == null || c.EndDate >= fromDate))
            .OrderByDescending(c => c.StartDate)
            .ToListAsync();

        var attendanceByEmployeeDate = attendances.ToDictionary(a => (a.EmployeeUuid, a.WorkDate), a => a);
        var leaveByEmployeeDate = new Dictionary<(Guid EmployeeUuid, DateOnly Date), string>();

        foreach (var leave in approvedLeaves)
        {
            for (var d = leave.StartDate; d <= leave.EndDate; d = d.AddDays(1))
            {
                if (DateOnly.FromDateTime(d) < fromDate || DateOnly.FromDateTime(d) > toDate)
                    continue;

                leaveByEmployeeDate[(leave.EmployeeUuid, DateOnly.FromDateTime(d))] = leave.LeaveLabel;
            }
        }

        var result = new List<AttendanceReportItemDTO>();
        var businessToday = DateOnly.FromDateTime(ToBusinessLocalTime(DateTime.UtcNow));

        foreach (var employee in employees.OrderBy(e => e.PersonUu.LastName).ThenBy(e => e.PersonUu.FirstName))
        {
            List<DateOnly> relevantDates;

            if (employeeUuid.HasValue && employeeUuid.Value != Guid.Empty)
            {
                var totalDays = toDate.DayNumber - fromDate.DayNumber + 1;
                relevantDates = Enumerable.Range(0, totalDays)
                    .Select(i => fromDate.AddDays(i))
                    .Where(d => d.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
                    .ToList();
            }
            else
            {
                var datesWithAttendance = attendances
                    .Where(a => a.EmployeeUuid == employee.Uuid)
                    .Select(a => a.WorkDate);

                var datesWithLeave = leaveByEmployeeDate
                    .Where(k => k.Key.EmployeeUuid == employee.Uuid)
                    .Select(k => k.Key.Date);

                relevantDates = datesWithAttendance
                    .Concat(datesWithLeave)
                    .Distinct()
                    .OrderBy(d => d)
                    .ToList();
            }

            foreach (var date in relevantDates)
            {
                attendanceByEmployeeDate.TryGetValue((employee.Uuid, date), out var attendance);
                leaveByEmployeeDate.TryGetValue((employee.Uuid, date), out var leaveLabel);

                var expectedStart = contracts
                    .Where(c => c.EmployeeUuid == employee.Uuid)
                    .Where(c => c.StartDate <= date && (c.EndDate == null || c.EndDate >= date))
                    .OrderByDescending(c => c.StartDate)
                    .Select(c => (TimeOnly?)c.WorkScheduleUu.DayStart)
                    .FirstOrDefault();

                var expectedEnd = contracts
                    .Where(c => c.EmployeeUuid == employee.Uuid)
                    .Where(c => c.StartDate <= date && (c.EndDate == null || c.EndDate >= date))
                    .OrderByDescending(c => c.StartDate)
                    .Select(c => (TimeOnly?)c.WorkScheduleUu.DayEnd)
                    .FirstOrDefault();

                var isFutureDate = date > businessToday;
                var (isLate, minutesLate) = isFutureDate ? (false, 0) : CalculateLate(attendance?.CheckIn, expectedStart);

                var status = isFutureDate
                    ? string.Empty
                    : attendance is null
                        ? leaveLabel ?? (employeeUuid.HasValue && employeeUuid.Value != Guid.Empty ? "Ausente" : "Sin marca")
                        : !attendance.CheckOut.HasValue
                            ? "Incompleto"
                            : IsOvertime(attendance.CheckOut, date, expectedEnd)
                                ? "Tiempo Extra"
                                : isLate
                                    ? "Tardía"
                                    : "Completo";

                result.Add(new AttendanceReportItemDTO
                {
                    EmployeeUuid = employee.Uuid,
                    EmployeeName = $"{employee.PersonUu.FirstName} {employee.PersonUu.LastName}",
                    DepartmentName = employee.DepartmentUu?.Name ?? "Sin departamento",
                    WorkDate = date,
                    ExpectedStartTime = expectedStart,
                    ExpectedEndTime = expectedEnd,
                    CheckIn = attendance?.CheckIn.HasValue == true ? NormalizeAsUtc(attendance.CheckIn.Value) : null,
                    CheckOut = attendance?.CheckOut.HasValue == true ? NormalizeAsUtc(attendance.CheckOut.Value) : null,
                    HoursWorked = attendance?.HoursWorked,
                    Status = status,
                    MinutesLate = minutesLate
                });
            }
        }

        return result;
    }

    public async Task<List<LateEntriesByEmployeeReportDTO>> GetLateEntriesByEmployeeReportAsync(
        Guid companyUuid,
        DateOnly fromDate,
        DateOnly toDate,
        Guid? departmentUuid = null,
        Guid? employeeUuid = null)
    {
        var general = await GetAttendanceReportAsync(companyUuid, fromDate, toDate, departmentUuid, employeeUuid);

        return general
            .Where(x => x.Status == "Tardía")
            .GroupBy(x => new { x.EmployeeUuid, x.EmployeeName, x.DepartmentName })
            .Select(g => new LateEntriesByEmployeeReportDTO
            {
                EmployeeUuid = g.Key.EmployeeUuid,
                EmployeeName = g.Key.EmployeeName,
                DepartmentName = g.Key.DepartmentName,
                TotalLateEntries = g.Count(),
                Details = g.OrderBy(x => x.WorkDate)
                    .Select(x => new LateEntryDetailDTO
                    {
                        EmployeeUuid = x.EmployeeUuid,
                        EmployeeName = x.EmployeeName,
                        DepartmentName = x.DepartmentName,
                        WorkDate = x.WorkDate,
                        ExpectedStartTime = x.ExpectedStartTime,
                        CheckIn = x.CheckIn,
                        MinutesLate = x.MinutesLate
                    })
                    .ToList()
            })
            .OrderByDescending(x => x.TotalLateEntries)
            .ThenBy(x => x.EmployeeName)
            .ToList();
    }

    public async Task<List<LeaveRequestReportItemDTO>> GetLeaveRequestReportAsync(
        Guid companyUuid,
        DateOnly fromDate,
        DateOnly toDate,
        string? statusFilter = null)
    {
        var query = _db.LeaveRequests
            .AsNoTracking()
            .Include(lr => lr.EmployeeUu)
                .ThenInclude(e => e.PersonUu)
            .Include(lr => lr.LeaveTypeUu)
            .Where(lr => lr.EmployeeUu.CompanyUuid == companyUuid && lr.DeletedAt == null)
            .Where(lr => DateOnly.FromDateTime(lr.StartDate) >= fromDate && DateOnly.FromDateTime(lr.EndDate) <= toDate);

        if (!string.IsNullOrWhiteSpace(statusFilter))
            query = query.Where(lr => lr.Status == statusFilter);

        var result = await query
            .OrderByDescending(lr => lr.CreatedAt)
            .Select(lr => new LeaveRequestReportItemDTO
            {
                RequestUuid = lr.Uuid,
                EmployeeUuid = lr.EmployeeUuid,
                EmployeeName = $"{lr.EmployeeUu.PersonUu.FirstName} {lr.EmployeeUu.PersonUu.LastName}",
                LeaveType = lr.LeaveTypeUu.Name,
                StartDate = DateOnly.FromDateTime(lr.StartDate),
                EndDate = DateOnly.FromDateTime(lr.EndDate),
                Status = lr.Status,
                CreatedAt = lr.CreatedAt
            })
            .ToListAsync();

        return result;
    }

    public async Task<List<PayrollReportItemDTO>> GetPayrollReportAsync(Guid companyUuid)
    {
        var settings = await _runtimeSettingsService.GetAsync();
        var employerRateTotal =
            settings.SocialSecurity.EmployerContributionsRates.CcssSem +
            settings.SocialSecurity.EmployerContributionsRates.CcssIvm +
            settings.SocialSecurity.EmployerContributionsRates.BancoPopularEmployerOther +
            settings.SocialSecurity.EmployerContributionsRates.AsignacionesFamiliares +
            settings.SocialSecurity.EmployerContributionsRates.Imas +
            settings.SocialSecurity.EmployerContributionsRates.Ina +
            settings.SocialSecurity.EmployerContributionsRates.BancoPopularEmployerLpt +
            settings.SocialSecurity.EmployerContributionsRates.Fcl +
            settings.SocialSecurity.EmployerContributionsRates.PensionComplementaria +
            settings.SocialSecurity.EmployerContributionsRates.Ins;

        var runs = await _db.PayrollRuns
            .AsNoTracking()
            .Include(pr => pr.PeriodUu)
            .Where(pr => pr.PeriodUu.CalendarUu.CompanyUuid == companyUuid)
            .OrderByDescending(pr => pr.CreatedAt)
            .ToListAsync();

        if (!runs.Any())
            return [];

        var runIds = runs.Select(r => r.Uuid).ToList();

        var payslipAgg = await _db.Payslips
            .AsNoTracking()
            .Where(ps => runIds.Contains(ps.PayrollRunUuid))
            .GroupBy(ps => ps.PayrollRunUuid)
            .Select(g => new
            {
                PayrollRunUuid = g.Key,
                TotalEmployees = g.Count(),
                TotalGross = g.Sum(x => x.GrossEarnings),
                TotalDeductions = g.Sum(x => x.TotalDeductions)
            })
            .ToListAsync();

        var aggByRun = payslipAgg.ToDictionary(x => x.PayrollRunUuid, x => x);

        return runs.Select(run =>
        {
            aggByRun.TryGetValue(run.Uuid, out var agg);

            var totalEmployees = agg?.TotalEmployees ?? 0;
            var totalGross = agg?.TotalGross ?? 0m;
            var totalDeductions = agg?.TotalDeductions ?? 0m;
            var totalNet = totalGross - totalDeductions;
            var totalEmployerContributions = totalGross * employerRateTotal;

            return new PayrollReportItemDTO
            {
                RunUuid = run.Uuid,
                PeriodNo = run.PeriodUu.PeriodNo,
                PeriodStart = run.PeriodUu.StartDate,
                PeriodEnd = run.PeriodUu.EndDate,
                TotalEmployees = totalEmployees,
                TotalGrossEarnings = totalGross,
                TotalDeductions = totalDeductions,
                TotalNetPaid = totalNet,
                TotalEmployerContributions = totalEmployerContributions,
                TotalEmployerCost = totalGross + totalEmployerContributions,
                Status = run.Status ?? "Ejecutado",
                ExecutedAt = run.ExecutedAt ?? run.CreatedAt
            };
        }).ToList();
    }

    public async Task<List<PayrollPayslipReportItemDTO>> GetPayrollPayslipReportAsync(Guid companyUuid)
    {
        var settings = await _runtimeSettingsService.GetAsync();
        var employerRateTotal =
            settings.SocialSecurity.EmployerContributionsRates.CcssSem +
            settings.SocialSecurity.EmployerContributionsRates.CcssIvm +
            settings.SocialSecurity.EmployerContributionsRates.BancoPopularEmployerOther +
            settings.SocialSecurity. EmployerContributionsRates.AsignacionesFamiliares +
            settings.SocialSecurity.EmployerContributionsRates.Imas +
            settings.SocialSecurity.EmployerContributionsRates.Ina +
            settings.SocialSecurity.EmployerContributionsRates.BancoPopularEmployerLpt +
            settings.SocialSecurity.EmployerContributionsRates.Fcl +
            settings.SocialSecurity.EmployerContributionsRates.PensionComplementaria +
            settings.SocialSecurity.EmployerContributionsRates.Ins;

        var payslips = await _db.Payslips
            .AsNoTracking()
            .Include(p => p.EmployeeUu)
                .ThenInclude(e => e.PersonUu)
            .Where(p => p.EmployeeUu.CompanyUuid == companyUuid &&
                       p.EmployeeUu.PersonUu.Email != "admin@kaiconstrucciones.cr")
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PayrollPayslipReportItemDTO
            {
                PayslipUuid = p.Uuid,
                EmployeeUuid = p.EmployeeUuid,
                EmployeeName = $"{p.EmployeeUu.PersonUu.FirstName} {p.EmployeeUu.PersonUu.LastName}",
                PeriodNo = p.PayrollRunUu.PeriodUu.PeriodNo,
                PeriodStart = p.PayrollRunUu.PeriodUu.StartDate,
                PeriodEnd = p.PayrollRunUu.PeriodUu.EndDate,
                CreatedAt = p.CreatedAt,
                GrossEarnings = p.GrossEarnings,
                TotalDeductions = p.TotalDeductions,
                NetPaid = p.GrossEarnings - p.TotalDeductions,
                EmployerContributions = p.GrossEarnings * employerRateTotal,
                EmployerTotalCost = p.GrossEarnings + (p.GrossEarnings * employerRateTotal)
            })
            .ToListAsync();

        return payslips;
    }

    private static bool IsOvertime(DateTime? checkOut, DateOnly workDate, TimeOnly? expectedEnd)
    {
        if (!checkOut.HasValue || !expectedEnd.HasValue)
            return false;

        var localCheckOut = ToBusinessLocalTime(checkOut.Value);
        var expectedEndDateTime = workDate.ToDateTime(expectedEnd.Value);
        return (localCheckOut - expectedEndDateTime).TotalMinutes >= 30;
    }

    private static (bool IsLate, int MinutesLate) CalculateLate(DateTime? checkIn, TimeOnly? expectedStart)
    {
        if (!checkIn.HasValue || !expectedStart.HasValue)
            return (false, 0);

        var localCheckIn = ToBusinessLocalTime(checkIn.Value);

        if (localCheckIn.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return (false, 0);

        var expectedDateTime = localCheckIn.Date + expectedStart.Value.ToTimeSpan();
        var delay = localCheckIn - expectedDateTime;

        if (delay < TimeSpan.FromMinutes(5))
            return (false, 0);

        return (true, (int)Math.Round(delay.TotalMinutes));
    }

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
