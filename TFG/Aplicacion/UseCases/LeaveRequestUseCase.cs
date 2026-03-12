using Aplicacion.DTOs.Employee.LeaveRequested;
using Aplicacion.Services;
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

        public async Task<bool> RequestIncapacity(Guid employeeUuid, CreateLeaveRequestIncapacityDTO dto)
        {
            // Validar attachments
            if (dto.Attachments == null || dto.Attachments.Count == 0)
                throw new ArgumentException("La incapacidad requiere al menos un documento adjunto.");

            // Validar rango de fechas
            if (dto.EndDate < dto.StartDate)
                throw new ArgumentException(UserFriendlyErrorMessages.InvalidLeaveDates);

            // Obtener fecha de hoy sin hora (00:00:00)
            var todayStart = DateTime.Today;
            var tomorrowStart = DateTime.Today.AddDays(1);
            
            // 🔴 VALIDACIÓN CRÍTICA: No puede ser para el día siguiente o posterior
            if (dto.StartDate >= tomorrowStart)
                throw new ArgumentException("La incapacidad no se puede solicitar para el día siguiente. Solo desde hoy en adelante.");
            
            // Validación: No en el pasado
            if (dto.EndDate < todayStart)
                throw new ArgumentException("No puedes solicitar incapacidad para fechas pasadas.");

            // Validar leave type
            var leaveType = await _db.LeaveTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(lt =>
                    lt.Uuid == dto.LeaveTypeUuid &&
                    lt.Code == "INC" &&
                    lt.DeletedAt == null);

            if (leaveType is null)
                throw new ArgumentException(UserFriendlyErrorMessages.LeaveRequestNotFound);

            // Validar empleado
            if (!await ValidateEmployee(employeeUuid))
                throw new ArgumentException(UserFriendlyErrorMessages.EmployeeNotFound);

            // 🔴 VALIDACIÓN CRÍTICA: No dos incapacidades misma fecha (a menos que esté rechazada)
            var duplicateIncapacity = await _db.LeaveRequests
                .AnyAsync(lr =>
                    lr.EmployeeUuid == employeeUuid &&
                    lr.LeaveTypeUuid == dto.LeaveTypeUuid &&
                    lr.StartDate <= dto.EndDate &&
                    lr.EndDate >= dto.StartDate &&
                    lr.DeletedAt == null &&
                    lr.Status != EntitiesStatus.Rejected);

            if (duplicateIncapacity)
                throw new ArgumentException("Ya existe una solicitud de incapacidad para esa fecha que no está rechazada.");

            // Normalizar fechas para incapacidad (solo date, sin hora)
            var (normalizedStartDate, normalizedEndDate) = NormalizeDates(dto.StartDate, dto.EndDate, null);

            // Calcular días
            var totalDays = CalculateDays(normalizedStartDate, normalizedEndDate);

            var request = new LeaveRequest
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = employeeUuid,
                LeaveTypeUuid = dto.LeaveTypeUuid,
                StartDate = normalizedStartDate,
                EndDate = normalizedEndDate,
                TotalDays = totalDays,
                Reason = dto.Reason,
                Status = EntitiesStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _db.LeaveRequests.Add(request);

            // Procesar attachments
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
                    throw new ArgumentException("El archivo adjunto no es válido (no es base64).");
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

        public async Task<bool> RequestVacations(Guid employeeUuid, CreateLeaveRequestDTO dto)
        {
            // Validar rango de fechas
            if (dto.EndDate < dto.StartDate)
                throw new ArgumentException(UserFriendlyErrorMessages.InvalidLeaveDates);

            var todayStart = DateTime.Today;
            
            // Validar que sea fecha futura o hoy
            if (dto.StartDate < todayStart)
                throw new ArgumentException("Las vacaciones deben ser a partir de hoy.");

            // Validar empleado
            if (!await ValidateEmployee(employeeUuid))
                throw new ArgumentException(UserFriendlyErrorMessages.EmployeeNotFound);

            // Validar leave type (cualquier tipo excepto incapacidad)
            var leaveType = await _db.LeaveTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(lt =>
                    lt.Uuid == dto.LeaveTypeUuid &&
                    lt.Code != "INC" &&
                    lt.DeletedAt == null);

            if (leaveType is null)
                throw new ArgumentException(UserFriendlyErrorMessages.LeaveRequestNotFound);

            // Para permisos por horas (PPAG/PNPAG con HoursRequested)
            bool isHourBased = dto.HoursRequested.HasValue && dto.HoursRequested > 0 &&
                               (leaveType.Code == "PPAG" || leaveType.Code == "PNPAG");

            DateTime normalizedStartDate, normalizedEndDate;
            decimal totalDays;

            if (isHourBased)
            {
                normalizedStartDate = dto.StartDate.Date;
                normalizedEndDate = dto.StartDate.Date;
                totalDays = Math.Round(dto.HoursRequested!.Value / 8.0m, 2);
            }
            else
            {
                // Normalizar fechas para solicitudes por días
                (normalizedStartDate, normalizedEndDate) = NormalizeDates(dto.StartDate, dto.EndDate, null);

                // Validar que no hay solapamiento con otra solicitud
                if (await HasOverlap(employeeUuid, normalizedStartDate, normalizedEndDate))
                    throw new ArgumentException("Ya tienes una solicitud de permiso/vacaciones en esas fechas.");

                // Validar feriados solo para vacaciones
                if (leaveType.Code == "VAC")
                {
                    var holidays = await _db.Holidays
                        .AsNoTracking()
                        .Where(h =>
                            h.DeletedAt == null &&
                            h.Date >= DateOnly.FromDateTime(normalizedStartDate) &&
                            h.Date <= DateOnly.FromDateTime(normalizedEndDate))
                        .ToListAsync();

                    if (holidays.Any())
                    {
                        var holidayDates = string.Join(", ", holidays.Select(h => h.Date.ToString("dd/MM/yyyy")));
                        throw new ArgumentException($"No puedes solicitar vacaciones en días feriados. Feriados encontrados: {holidayDates}");
                    }
                }

                totalDays = CalculateDays(normalizedStartDate, normalizedEndDate);

                // Validar disponibilidad solo para vacaciones
                if (leaveType.Code == "VAC")
                {
                    var balance = await GetVacationBalance(employeeUuid);
                    if (totalDays > balance.AvailableDays)
                        throw new ArgumentException($"No tienes suficientes días de vacaciones disponibles. Solicitas {totalDays} días pero solo tienes {balance.AvailableDays} disponibles.");
                }
            }

            var request = new LeaveRequest
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = employeeUuid,
                LeaveTypeUuid = dto.LeaveTypeUuid,
                StartDate = normalizedStartDate,
                EndDate = normalizedEndDate,
                TotalDays = totalDays,
                Reason = dto.Reason,
                Status = EntitiesStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _db.LeaveRequests.Add(request);
            await _db.SaveChangesAsync();

            return true;
        }

        // Nueva función para solicitar permisos (con/sin goce) 
        public async Task<bool> RequestPermission(Guid employeeUuid, CreateLeaveRequestDTO dto)
        {
            // Validar rango de fechas
            if (dto.EndDate < dto.StartDate)
                throw new ArgumentException(UserFriendlyErrorMessages.InvalidLeaveDates);

            var todayStart = DateTime.Today;
            
            // Validar que sea fecha futura o hoy
            if (dto.StartDate < todayStart)
                throw new ArgumentException("Los permisos deben ser a partir de hoy.");

            // Validar empleado
            if (!await ValidateEmployee(employeeUuid))
                throw new ArgumentException(UserFriendlyErrorMessages.EmployeeNotFound);

            // Validar leave type (PERMISO_GS o PERMISO_SG)
            var leaveType = await _db.LeaveTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(lt =>
                    lt.Uuid == dto.LeaveTypeUuid &&
                    (lt.Code == "PERMISO_GS" || lt.Code == "PERMISO_SG") &&
                    lt.DeletedAt == null);

            if (leaveType is null)
                throw new ArgumentException("El tipo de permiso no es válido.");

            // Validar que no sea feriado
            var holidays = await _db.Holidays
                .AsNoTracking()
                .Where(h => 
                    h.DeletedAt == null &&
                    h.Date >= DateOnly.FromDateTime(dto.StartDate) &&
                    h.Date <= DateOnly.FromDateTime(dto.EndDate))
                .ToListAsync();

            if (holidays.Any())
            {
                var holidayDates = string.Join(", ", holidays.Select(h => h.Date.ToString("dd/MM/yyyy")));
                throw new ArgumentException($"No puedes solicitar permisos en días feriados. Feriados encontrados: {holidayDates}");
            }

            // Normalizar fechas
            var (normalizedStartDate, normalizedEndDate) = NormalizeDates(dto.StartDate, dto.EndDate, null);

            // Validar que no hay solapamiento
            if (await HasOverlap(employeeUuid, normalizedStartDate, normalizedEndDate))
                throw new ArgumentException("Ya tienes una solicitud en esas fechas.");

            var totalDays = CalculateDays(normalizedStartDate, normalizedEndDate);

            var request = new LeaveRequest
            {
                Uuid = Guid.CreateVersion7(),
                EmployeeUuid = employeeUuid,
                LeaveTypeUuid = dto.LeaveTypeUuid,
                StartDate = normalizedStartDate,
                EndDate = normalizedEndDate,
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

        public async Task<bool> Approve(Guid leaveRequestUuid, ClaimsPrincipal principal)
        {
            var request = await _db.LeaveRequests
                .Include(lr => lr.LeaveTypeUu)
                .FirstOrDefaultAsync(lr =>
                    lr.Uuid == leaveRequestUuid &&
                    lr.Status == EntitiesStatus.Pending &&
                    lr.DeletedAt == null);

            if (request is null)
                throw new ArgumentException(UserFriendlyErrorMessages.LeaveRequestNotFound);

            request.Status = EntitiesStatus.Approved;
            request.ApprovedAt = DateTime.UtcNow;
            request.ApprovedBy = principal.GetPersonId();

            // 🔴 CRÍTICO: Si es vacaciones, descontar días disponibles
            // Nota: Requiere implementación de LeaveBalance en BD
            if (request.LeaveTypeUu?.Code == "VAC" && request.TotalDays > 0)
            {
                // TODO: Implementar descuento de días cuando LeaveBalance esté disponible
                // var leaveBalance = await _db.LeaveBalances
                //     .FirstOrDefaultAsync(lb => 
                //         lb.EmployeeUuid == request.EmployeeUuid &&
                //         lb.LeaveTypeUuid == request.LeaveTypeUuid);
                // if (leaveBalance != null)
                // {
                //     leaveBalance.UsedDays += request.TotalDays;
                //     leaveBalance.AvailableDays -= request.TotalDays;
                // }
            }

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

            var requestReason = request.Reason ?? string.Empty;
            request.Status = EntitiesStatus.Rejected;
            request.Reason = $"{requestReason}||REJECTION_REASON||{reason}";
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

            var earnedDays = (decimal)daysWorked / 365m * 12m;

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
        /// Normaliza fechas según el tipo de solicitud:
        /// - Si es por horas: Mantiene date y time
        /// - Si es por días: Solo mantiene la date (hora = 00:00:00)
        /// </summary>
        private static (DateTime startDate, DateTime endDate) NormalizeDates(DateTime startDate, DateTime endDate, decimal? hoursRequested)
        {
            if (hoursRequested.HasValue && hoursRequested > 0)
            {
                // Solicitud por horas: mantener date y time
                return (startDate, endDate);
            }
            else
            {
                // Solicitud por días: solo fecha (00:00:00)
                return (startDate.Date, endDate.Date);
            }
        }

        /// <summary>
        /// Calcula las días totales entre dos fechas, incluyendo ambos extremos
        /// </summary>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <returns></returns>
        private static decimal CalculateDays(DateTime start, DateTime end)
        {
            return (decimal)((end.Date - start.Date).TotalDays + 1);
        }

        /// <summary>
        /// Valida que no haya solapamiento de fechas con otras solicitudes aprobadas
        /// </summary>
        /// <param name="employeeUuid"></param>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <returns></returns>
        private async Task<bool> HasOverlap(Guid employeeUuid, DateTime start, DateTime end)
        {
            return await _db.LeaveRequests.AnyAsync(lr =>
                lr.EmployeeUuid == employeeUuid &&
                lr.Status == EntitiesStatus.Approved &&
                lr.DeletedAt == null &&
                lr.StartDate <= end &&
                lr.EndDate >= start);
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
