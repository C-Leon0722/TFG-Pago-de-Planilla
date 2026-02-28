using Aplicacion.DTOs.Reports;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.UseCases;

public class ReportUseCase
{
    private readonly TFGContext _db;

    public ReportUseCase(TFGContext db)
    {
        _db = db;
    }

    public async Task<List<AttendanceReportItemDTO>> GetAttendanceReportAsync(
        Guid companyUuid, 
        DateOnly fromDate, 
        DateOnly toDate)
    {
        var result = await _db.Attendances
            .AsNoTracking()
            .Include(a => a.EmployeeUu)
                .ThenInclude(e => e.PersonUu)
            .Include(a => a.EmployeeUu)
                .ThenInclude(e => e.DepartmentUu)
            .Where(a => a.EmployeeUu.CompanyUuid == companyUuid && a.DeletedAt == null)
            .Where(a => a.WorkDate >= fromDate && a.WorkDate <= toDate)
            .OrderBy(a => a.WorkDate)
            .ThenBy(a => a.EmployeeUu.PersonUu.LastName)
            .Select(a => new AttendanceReportItemDTO
            {
                EmployeeUuid = a.EmployeeUuid,
                EmployeeName = $"{a.EmployeeUu.PersonUu.FirstName} {a.EmployeeUu.PersonUu.LastName}",
                DepartmentName = a.EmployeeUu.DepartmentUu.Name ?? "Sin departamento",
                WorkDate = a.WorkDate,
                CheckIn = a.CheckIn,
                CheckOut = a.CheckOut,
                HoursWorked = a.HoursWorked
            })
            .ToListAsync();

        return result;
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
            .Where(lr => lr.StartDate >= fromDate && lr.EndDate <= toDate);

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
                StartDate = lr.StartDate,
                EndDate = lr.EndDate,
                Status = lr.Status,
                CreatedAt = lr.CreatedAt
            })
            .ToListAsync();

        return result;
    }

    public async Task<List<PayrollReportItemDTO>> GetPayrollReportAsync(Guid companyUuid)
    {
        var result = await _db.PayrollRuns
            .AsNoTracking()
            .Include(pr => pr.PeriodUu)
            .Where(pr => pr.PeriodUu.CalendarUu.CompanyUuid == companyUuid)
            .OrderByDescending(pr => pr.CreatedAt)
            .Select(pr => new PayrollReportItemDTO
            {
                RunUuid = pr.Uuid,
                PeriodNo = pr.PeriodUu.PeriodNo,
                PeriodStart = pr.PeriodUu.StartDate,
                PeriodEnd = pr.PeriodUu.EndDate,
                TotalEmployees = _db.Payslips
                    .Count(ps => ps.CreatedAt >= pr.PeriodUu.StartDate.ToDateTime(TimeOnly.MinValue) 
                        && ps.CreatedAt <= pr.PeriodUu.EndDate.ToDateTime(TimeOnly.MaxValue)),
                TotalGrossEarnings = _db.Payslips
                    .Where(ps => ps.CreatedAt >= pr.PeriodUu.StartDate.ToDateTime(TimeOnly.MinValue) 
                        && ps.CreatedAt <= pr.PeriodUu.EndDate.ToDateTime(TimeOnly.MaxValue))
                    .Sum(ps => ps.GrossEarnings),
                TotalDeductions = _db.Payslips
                    .Where(ps => ps.CreatedAt >= pr.PeriodUu.StartDate.ToDateTime(TimeOnly.MinValue) 
                        && ps.CreatedAt <= pr.PeriodUu.EndDate.ToDateTime(TimeOnly.MaxValue))
                    .Sum(ps => ps.TotalDeductions),
                Status = pr.Status ?? "Ejecutado",
                ExecutedAt = pr.ExecutedAt ?? pr.CreatedAt
            })
            .ToListAsync();

        return result;
    }
}
