using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace Aplicacion.UseCases
{
    public class OvertimeUseCase
    {
        private readonly TFGContext _db;

        public OvertimeUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<bool> RequestOvertime(Guid employeeUuid, DateOnly workDate, decimal hoursRequested, string rateType)
        {
            if (hoursRequested <= 0 || hoursRequested > 4)
                return false;

            if (!IsValidRateType(rateType))
                return false;

            var employeeValid = await _db.Employees.AnyAsync(e =>
                e.Uuid == employeeUuid &&
                e.Status == EntitiesStatus.Active &&
                e.DeletedAt == null);

            if (!employeeValid)
                return false;

            var request = new OvertimeRequest
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = employeeUuid,
                RequestDate = workDate,
                HoursRequested = hoursRequested,
                RateType = rateType,
                Status = EntitiesStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _db.OvertimeRequests.Add(request);
            await _db.SaveChangesAsync();

            return true;
        }

        #region Getters

        public async Task<List<OvertimeRequest>> GetMine(Guid employeeUuid)
        {
            return await _db.OvertimeRequests
                .AsNoTracking()
                .Where(o =>
                    o.EmployeeUuid == employeeUuid &&
                    o.DeletedAt == null)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<OvertimeRequest>> GetByCompany(Guid companyUuid)
        {
            return await _db.OvertimeRequests
                .AsNoTracking()
                .Include(o => o.EmployeeUu)
                .Where(o =>
                    o.EmployeeUu.CompanyUuid == companyUuid &&
                    o.DeletedAt == null)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        #endregion

        #region  Approval / Rejection

        public async Task<bool> Approve( Guid overtimeRequestUuid,  decimal hoursApproved)
        {
            if (hoursApproved <= 0 || hoursApproved > 4)
                return false;

            var request = await _db.OvertimeRequests
                .FirstOrDefaultAsync(o =>
                    o.Uuid == overtimeRequestUuid &&
                    o.Status == EntitiesStatus.Pending &&
                    o.DeletedAt == null);

            if (request is null)
                return false;

            request.Status = EntitiesStatus.Approved;
            request.UpdatedAt = DateTime.UtcNow;

            var entry = new OvertimeEntry
            {
                Uuid = Guid.CreateVersion7(),
                OvertimeRequestUuid = request.Uuid,
                WorkDate = request.RequestDate,
                HoursApproved = hoursApproved,
                RateType = request.RateType
            };

            _db.OvertimeEntries.Add(entry);
            await _db.SaveChangesAsync();

            return true;
        }

        public async Task<bool> Reject(Guid overtimeRequestUuid)
        {
            var request = await _db.OvertimeRequests
                .FirstOrDefaultAsync(o =>
                    o.Uuid == overtimeRequestUuid &&
                    o.Status == EntitiesStatus.Pending &&
                    o.DeletedAt == null);

            if (request is null)
                return false;

            request.Status = EntitiesStatus.Rejected;
            request.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return true;
        }

        #endregion

        #region Validaciones

        private static bool IsValidRateType(string rateType)
        {
            return rateType == OvertimeRateType.Extra15 ||
                   rateType == OvertimeRateType.Double ||
                   rateType == OvertimeRateType.Triple;
        }

        #endregion
    }
}
