using Aplicacion.DTOs.Employee.LeaveRequested;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Aplicacion.UseCases
{
    public class LeaveRequestUseCase
    {
        private readonly TFGContext _db;

        public LeaveRequestUseCase(TFGContext db)
        {
            _db = db;
        }



        public async Task<bool> RequestLeave( Guid acountUuid, CreateLeaveRequestDTO dto)
        {
            var employeeUuid = await _db.Accounts
                .AsNoTracking()
                .Where(a => 
                    a.Uuid == acountUuid &&
                    a.DeletedAt == null)
                .Select(a => a.EmployeeUuid)
                .FirstOrDefaultAsync();

            if (dto.EndDate < dto.StartDate)
                return false;

            if (!await ValidateEmployee(employeeUuid))
                return false;

            var leaveType = await _db.LeaveTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(lt =>
                    lt.Uuid == dto.LeaveTypeUuid &&
                    lt.DeletedAt == null);

            if (leaveType is null)
                return false;

            if (await HasOverlap(employeeUuid, dto.StartDate, dto.EndDate))
                return false;

            var totalDays = CalculateDays(dto.StartDate, dto.EndDate);

            var request = new LeaveRequest
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = employeeUuid,
                LeaveTypeUuid = dto.LeaveTypeUuid,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                TotalDays = totalDays,
                Reason = dto.Reason,
                Status = EntitiesStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _db.LeaveRequests.Add(request);
            await _db.SaveChangesAsync();

            return true;
        }

        public async Task<List<LeaveRequest>> GetEmployeeRequests(Guid employeeUuid)
        {
            return await _db.LeaveRequests
                .AsNoTracking()
                .Where(lr =>
                    lr.EmployeeUu.Account!.Uuid == employeeUuid &&
                    lr.DeletedAt == null)
                .OrderByDescending(lr => lr.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> Approve(Guid leaveRequestUuid, ClaimsPrincipal principal)
        {
            var request = await _db.LeaveRequests
                .FirstOrDefaultAsync(lr =>
                    lr.Uuid == leaveRequestUuid &&
                    lr.Status == EntitiesStatus.Pending &&
                    lr.DeletedAt == null);

            if (request is null)
                return false;

            request.Status = EntitiesStatus.Approved;
            request.ApprovedAt = DateTime.UtcNow;
            request.ApprovedBy = principal.GetPersonId();

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> Reject( Guid leaveRequestUuid, string reason, ClaimsPrincipal principal)
        {
            var request = await _db.LeaveRequests
                .FirstOrDefaultAsync(lr =>
                    lr.Uuid == leaveRequestUuid &&
                    lr.Status == EntitiesStatus.Pending &&
                    lr.DeletedAt == null);

            if (request is null)
                return false;

            request.Status = EntitiesStatus.Rejected;
            request.Reason = reason;
            request.ApprovedAt = DateTime.UtcNow;
            request.ApprovedBy = principal.GetPersonId();

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<List<LeaveRequest>> GetByCompany(Guid companyUuid)
        {
            return await _db.LeaveRequests
                .AsNoTracking()
                .Include(lr => lr.EmployeeUu)
                .Where(lr =>
                    lr.EmployeeUu.CompanyUuid == companyUuid &&
                    lr.DeletedAt == null)
                .OrderByDescending(lr => lr.CreatedAt)
                .ToListAsync();
        }


        private static decimal CalculateDays(DateOnly start, DateOnly end)
        {
            return (end.DayNumber - start.DayNumber) + 1;
        }

        private async Task<bool> HasOverlap( Guid employeeUuid,  DateOnly start, DateOnly end)
        {
            return await _db.LeaveRequests.AnyAsync(lr =>
                lr.EmployeeUuid == employeeUuid &&
                lr.Status == EntitiesStatus.Approved &&
                lr.DeletedAt == null &&
                start <= lr.EndDate &&
                end >= lr.StartDate);
        }

        private async Task<bool> ValidateEmployee(Guid employeeUuid)
        {
            return await _db.Employees.AnyAsync(e =>
                e.Uuid == employeeUuid &&
                e.Status == EntitiesStatus.Active &&
                e.DeletedAt == null);
        }
    }
}
