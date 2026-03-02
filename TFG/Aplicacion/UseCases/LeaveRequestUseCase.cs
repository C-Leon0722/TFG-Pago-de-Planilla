using Aplicacion.DTOs.Employee.LeaveRequested;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Aplicacion.UseCases
{
    public class LeaveRequestUseCase
    {
        private readonly TFGContext _db;

        public LeaveRequestUseCase(TFGContext db)
        {
            _db = db;
        }

        #region Incapacities

        public async Task<bool> RequestIncapacity( Guid employeeUuid, CreateLeaveRequestIncapacityDTO dto)
        {
            if (dto.Attachments == null || dto.Attachments.Count == 0)
                return false;

            if (dto.EndDate < dto.StartDate)
                return false;

            var today = DateOnly.FromDateTime(DateTime.Today);
            if (dto.StartDate < today || dto.EndDate < today)
                return false;

            var leaveType = await _db.LeaveTypes
                .FirstOrDefaultAsync(lt =>
                    lt.Uuid == dto.LeaveTypeUuid &&
                    lt.Code == "INC" &&
                    lt.DeletedAt == null);

            if (leaveType is null)
                return false;

            if (!await ValidateEmployee(employeeUuid))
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

            foreach (var file in dto.Attachments)
            {
                var content = file.ContentBase64 ?? string.Empty;
                var sizeBytes = 0L;

                try
                {
                    sizeBytes = Convert.FromBase64String(content).LongLength;
                }
                catch
                {
                    return false;
                }

                var sha256 = ComputeSha256(content);

                var attachment = new LeaveAttachment
                {
                    Uuid = Guid.CreateVersion7(),
                    LeaveRequestUuid = request.Uuid,
                    FileName = file.FileName,
                    ContentType = file.ContentType,
                    ContentBase64 = content,
                    SizeBytes = sizeBytes,
                    Sha256 = sha256,
                    CreatedAt = DateTime.UtcNow
                };

                _db.LeaveAttachments.Add(attachment);
            }

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<List<LeaveAttachmentResponseDTO>> GetAttachments(Guid leaveRequestUuid)
        {
            return await _db.LeaveAttachments
                .AsNoTracking()
                .Where(a =>
                    a.LeaveRequestUuid == leaveRequestUuid &&
                    a.DeletedAt == null)
                .Select(a => new LeaveAttachmentResponseDTO
                {
                    Uuid = a.Uuid,
                    FileName = a.FileName,
                    ContentType = a.ContentType,
                    CreatedAt = a.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<LeaveAttachment?> GetAttachmentFile(Guid attachmentUuid)
        {
            return await _db.LeaveAttachments
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.Uuid == attachmentUuid &&
                    a.DeletedAt == null);
        }

        #endregion

        #region Vacations

        public async Task<bool> RequestVacations (Guid employeeUuid, CreateLeaveRequestDTO dto)
        {
            if (dto.EndDate < dto.StartDate)
                return false;

            var today = DateOnly.FromDateTime(DateTime.Today);
            if (dto.StartDate < today || dto.EndDate < today)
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

            if (string.Equals(leaveType.Code, "VAC", StringComparison.OrdinalIgnoreCase))
            {
                var balance = await GetVacationBalance(employeeUuid);
                if (totalDays > balance.AvailableDays)
                    return false;
            }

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

        #endregion

        #region Approve, Reject

        public async Task<bool> Approve (Guid leaveRequestUuid, ClaimsPrincipal principal)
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

        public async Task<bool> Reject (Guid leaveRequestUuid, string reason, ClaimsPrincipal principal)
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

        #endregion

        #region Getters

        /// <summary>
        /// Obtiene todas las solicitudes de un empleado
        /// </summary>
        /// <param name="employeeUuid"></param>
        /// <returns></returns>
        public async Task<List<LeaveRequest>> GetEmployeeRequests(Guid employeeUuid)
        {
            return await _db.LeaveRequests
                .AsNoTracking()
                .Where(lr =>
                    lr.EmployeeUuid == employeeUuid &&
                    lr.DeletedAt == null)
                
                .OrderByDescending(lr => lr.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Obtiene todas las solicitudes de un empleado por tipo de solicitud
        /// </summary>
        /// <param name="employeeUuid"></param>
        /// <returns></returns>
        public async Task<List<LeaveRequest>> GetEmployeeRequests(Guid employeeUuid, Guid leaveRequestType)
        {
            return await _db.LeaveRequests
                .AsNoTracking()
                .Where(lr =>
                    lr.EmployeeUuid == employeeUuid &&
                    lr.DeletedAt == null)
                .Where(lr => lr.LeaveTypeUuid == leaveRequestType)
                .OrderByDescending(lr => lr.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Obtiene todas las solicitudes de una empresa
        /// </summary>
        /// <param name="companyUuid"></param>
        /// <returns></returns>
        public async Task<List<LeaveRequest>> GetByCompany (Guid companyUuid)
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

        /// <summary>
        /// Obtiene todas las solicitudes de una empresa
        /// </summary>
        /// <param name="companyUuid"></param>
        /// <returns></returns>
        public async Task<List<LeaveRequest>> GetByCompany (Guid companyUuid, Guid leaveRequestType)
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

        /// <summary>
        /// Obtiene las vacaciones disponibles de un empleado
        /// </summary>
        /// <param name="employeeUuid"></param>
        /// <returns></returns>
        public async Task<VacationsDTO> GetVacationBalance(Guid employeeUuid)
        {
            var employee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.Uuid == employeeUuid &&
                    e.DeletedAt == null);

            if (employee is null)
                return new VacationsDTO();

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var daysWorked = today.DayNumber - employee.HireDate.DayNumber;

            if (daysWorked < 0)
                daysWorked = 0;

            var earnedDays = (decimal)daysWorked / 365m * 14m;

            earnedDays = Math.Round(earnedDays, 2);

            var usedDays = await _db.LeaveRequests
                .Where(lr =>
                    lr.EmployeeUuid == employeeUuid &&
                    lr.Status == EntitiesStatus.Approved &&
                    lr.DeletedAt == null &&
                    _db.LeaveTypes.Any(lt =>
                        lt.Uuid == lr.LeaveTypeUuid &&
                        lt.Code == "VAC"))
                .SumAsync(lr => lr.TotalDays);

            var availableDays = earnedDays - usedDays;
            if (availableDays < 0)
                availableDays = 0;

            return new VacationsDTO
            {
                EarnedDays = earnedDays,
                UsedDays = usedDays,
                AvailableDays = Math.Round(availableDays, 2)
            };
        }

        public async Task<Guid?> GetLeaveTypeUuidByCode(string code)
        {
            var leaveType = await _db.LeaveTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(lt =>
                    lt.Code == code &&
                    lt.DeletedAt == null);
            return leaveType?.Uuid;
        }

        #endregion

        #region Director Approval

        public async Task<List<DirectorApprovalItemDTO>> GetPendingForDirector(Guid directorEmployeeUuid)
        {
            var director = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Uuid == directorEmployeeUuid && e.DeletedAt == null);

            if (director is null)
            {
                return [];
            }

            var query = _db.LeaveRequests
                .AsNoTracking()
                .Include(lr => lr.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Include(lr => lr.EmployeeUu)
                    .ThenInclude(e => e.DepartmentUu)
                .Include(lr => lr.LeaveTypeUu)
                .Where(lr => lr.DeletedAt == null)
                .Where(lr => lr.Status == EntitiesStatus.Pending)
                .Where(lr => lr.EmployeeUuid != directorEmployeeUuid);

            if (director.DepartmentUuid.HasValue)
            {
                query = query.Where(lr => lr.EmployeeUu.DepartmentUuid == director.DepartmentUuid);
            }
            else
            {
                query = query.Where(lr => lr.EmployeeUu.CompanyUuid == director.CompanyUuid);
            }

            return await query
                .OrderByDescending(lr => lr.CreatedAt)
                .Select(lr => new DirectorApprovalItemDTO
                {
                    RequestUuid = lr.Uuid,
                    EmployeeUuid = lr.EmployeeUuid,
                    EmployeeName = $"{lr.EmployeeUu.PersonUu.FirstName} {lr.EmployeeUu.PersonUu.LastName}",
                    DepartmentName = lr.EmployeeUu.DepartmentUu != null ? lr.EmployeeUu.DepartmentUu.Name : "Sin departamento",
                    LeaveTypeName = lr.LeaveTypeUu.Name,
                    Reason = lr.Reason,
                    StartDate = lr.StartDate,
                    EndDate = lr.EndDate,
                    TotalDays = lr.TotalDays,
                    Status = lr.Status,
                    CreatedAt = lr.CreatedAt,
                    ApprovedAt = lr.ApprovedAt
                })
                .ToListAsync();
        }

        public async Task<List<DirectorApprovalItemDTO>> GetHistoryForDirector(Guid directorEmployeeUuid)
        {
            var director = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Uuid == directorEmployeeUuid && e.DeletedAt == null);

            if (director is null)
            {
                return [];
            }

            var query = _db.LeaveRequests
                .AsNoTracking()
                .Include(lr => lr.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Include(lr => lr.EmployeeUu)
                    .ThenInclude(e => e.DepartmentUu)
                .Include(lr => lr.LeaveTypeUu)
                .Where(lr => lr.DeletedAt == null)
                .Where(lr => lr.Status == EntitiesStatus.Approved || lr.Status == EntitiesStatus.Rejected)
                .Where(lr => lr.EmployeeUuid != directorEmployeeUuid);

            if (director.DepartmentUuid.HasValue)
            {
                query = query.Where(lr => lr.EmployeeUu.DepartmentUuid == director.DepartmentUuid);
            }
            else
            {
                query = query.Where(lr => lr.EmployeeUu.CompanyUuid == director.CompanyUuid);
            }

            return await query
                .OrderByDescending(lr => lr.ApprovedAt ?? lr.CreatedAt)
                .Select(lr => new DirectorApprovalItemDTO
                {
                    RequestUuid = lr.Uuid,
                    EmployeeUuid = lr.EmployeeUuid,
                    EmployeeName = $"{lr.EmployeeUu.PersonUu.FirstName} {lr.EmployeeUu.PersonUu.LastName}",
                    DepartmentName = lr.EmployeeUu.DepartmentUu != null ? lr.EmployeeUu.DepartmentUu.Name : "Sin departamento",
                    LeaveTypeName = lr.LeaveTypeUu.Name,
                    Reason = lr.Reason,
                    StartDate = lr.StartDate,
                    EndDate = lr.EndDate,
                    TotalDays = lr.TotalDays,
                    Status = lr.Status,
                    CreatedAt = lr.CreatedAt,
                    ApprovedAt = lr.ApprovedAt
                })
                .ToListAsync();
        }

        public async Task<List<DirectorApprovalItemDTO>> GetPendingByCompany(Guid companyUuid)
        {
            return await _db.LeaveRequests
                .AsNoTracking()
                .Include(lr => lr.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Include(lr => lr.EmployeeUu)
                    .ThenInclude(e => e.DepartmentUu)
                .Include(lr => lr.LeaveTypeUu)
                .Where(lr => lr.DeletedAt == null)
                .Where(lr => lr.Status == EntitiesStatus.Pending)
                .Where(lr => lr.EmployeeUu.CompanyUuid == companyUuid)
                .OrderByDescending(lr => lr.CreatedAt)
                .Select(lr => new DirectorApprovalItemDTO
                {
                    RequestUuid = lr.Uuid,
                    EmployeeUuid = lr.EmployeeUuid,
                    EmployeeName = $"{lr.EmployeeUu.PersonUu.FirstName} {lr.EmployeeUu.PersonUu.LastName}",
                    DepartmentName = lr.EmployeeUu.DepartmentUu != null ? lr.EmployeeUu.DepartmentUu.Name : "Sin departamento",
                    LeaveTypeName = lr.LeaveTypeUu.Name,
                    Reason = lr.Reason,
                    StartDate = lr.StartDate,
                    EndDate = lr.EndDate,
                    TotalDays = lr.TotalDays,
                    Status = lr.Status,
                    CreatedAt = lr.CreatedAt,
                    ApprovedAt = lr.ApprovedAt
                })
                .ToListAsync();
        }

        public async Task<List<DirectorApprovalItemDTO>> GetHistoryByCompany(Guid companyUuid)
        {
            return await _db.LeaveRequests
                .AsNoTracking()
                .Include(lr => lr.EmployeeUu)
                    .ThenInclude(e => e.PersonUu)
                .Include(lr => lr.EmployeeUu)
                    .ThenInclude(e => e.DepartmentUu)
                .Include(lr => lr.LeaveTypeUu)
                .Where(lr => lr.DeletedAt == null)
                .Where(lr => lr.Status == EntitiesStatus.Approved || lr.Status == EntitiesStatus.Rejected)
                .Where(lr => lr.EmployeeUu.CompanyUuid == companyUuid)
                .OrderByDescending(lr => lr.ApprovedAt ?? lr.CreatedAt)
                .Select(lr => new DirectorApprovalItemDTO
                {
                    RequestUuid = lr.Uuid,
                    EmployeeUuid = lr.EmployeeUuid,
                    EmployeeName = $"{lr.EmployeeUu.PersonUu.FirstName} {lr.EmployeeUu.PersonUu.LastName}",
                    DepartmentName = lr.EmployeeUu.DepartmentUu != null ? lr.EmployeeUu.DepartmentUu.Name : "Sin departamento",
                    LeaveTypeName = lr.LeaveTypeUu.Name,
                    Reason = lr.Reason,
                    StartDate = lr.StartDate,
                    EndDate = lr.EndDate,
                    TotalDays = lr.TotalDays,
                    Status = lr.Status,
                    CreatedAt = lr.CreatedAt,
                    ApprovedAt = lr.ApprovedAt
                })
                .ToListAsync();
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Calcula las días totales entre dos fechas, incluyendo ambos extremos
        /// </summary>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <returns></returns>
        private static decimal CalculateDays(DateOnly start, DateOnly end)
        {
            return (end.DayNumber - start.DayNumber) + 1;
        }

        /// <summary>
        /// Valida que no haya solapamiento de fechas con otras solicitudes aprobadas
        /// </summary>
        /// <param name="employeeUuid"></param>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <returns></returns>
        private async Task<bool> HasOverlap( Guid employeeUuid,  DateOnly start, DateOnly end)
        {
            return await _db.LeaveRequests.AnyAsync(lr =>
                lr.EmployeeUuid == employeeUuid &&
                lr.Status == EntitiesStatus.Approved &&
                lr.DeletedAt == null &&
                start <= lr.EndDate &&
                end >= lr.StartDate);
        }

        /// <summary>
        /// Valida que el empleado exista y esté activo
        /// </summary>
        /// <param name="employeeUuid"></param>
        /// <returns></returns>
        private async Task<bool> ValidateEmployee(Guid employeeUuid)
        {
            return await _db.Employees.AnyAsync(e =>
                e.Uuid == employeeUuid &&
                e.Status == EntitiesStatus.Active &&
                e.DeletedAt == null);
        }

        #endregion

        #region Delete

        public async Task<bool> DeletePending(Guid leaveRequestUuid, ClaimsPrincipal principal)
        {
            var employeeUuid = principal.GetEmployeeUuid();

            var affected = await _db.LeaveRequests
                .Where(lr =>
                    lr.Uuid == leaveRequestUuid &&
                    lr.EmployeeUuid == employeeUuid &&
                    lr.Status == EntitiesStatus.Pending &&
                    lr.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(lr => lr.DeletedAt, DateTime.UtcNow)
                    .SetProperty(lr => lr.Status, EntitiesStatus.Deleted)
                    .SetProperty(lr => lr.DeletedBy, principal.GetPersonId()));

            return affected == 1;
        }

        #endregion

        private static string ComputeSha256(string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            var hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

    }
}
