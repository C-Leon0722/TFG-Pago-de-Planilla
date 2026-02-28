using Aplicacion.DTOs.Notifications;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.UseCases
{
    public class NotificationUseCase
    {
        private readonly TFGContext _db;

        public NotificationUseCase(TFGContext db)
        {
            _db = db;
        }

        public async Task<List<NotificationFeedItemDTO>> GetFeed(Guid employeeUuid, string roleName)
        {
            var normalizedRole = (roleName ?? string.Empty).Trim();

            if (string.Equals(normalizedRole, "Director", StringComparison.OrdinalIgnoreCase))
            {
                return await GetDirectorFeed(employeeUuid);
            }

            if (string.Equals(normalizedRole, "RRHH", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(normalizedRole, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return await GetHrAdminFeed(employeeUuid);
            }

            return await GetEmployeeFeed(employeeUuid);
        }

        private async Task<List<NotificationFeedItemDTO>> GetEmployeeFeed(Guid employeeUuid)
        {
            var notifications = new List<NotificationFeedItemDTO>();

            var requests = await _db.LeaveRequests
                .AsNoTracking()
                .Include(x => x.LeaveTypeUu)
                .Where(x => x.EmployeeUuid == employeeUuid && x.DeletedAt == null)
                .OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt)
                .Take(20)
                .ToListAsync();

            notifications.AddRange(requests.Select(r => new NotificationFeedItemDTO
            {
                Id = $"request:{r.Uuid}:{r.Status?.ToLowerInvariant()}",
                Type = "Solicitud",
                Title = $"Solicitud de {r.LeaveTypeUu.Name}",
                Message = r.Status switch
                {
                    EntitiesStatus.Approved => "Tu solicitud fue aprobada.",
                    EntitiesStatus.Rejected => "Tu solicitud fue rechazada.",
                    _ => "Tu solicitud está pendiente."
                },
                CreatedAt = r.UpdatedAt ?? r.CreatedAt,
                Link = "/mis-solicitudes"
            }));

            var payslips = await _db.Payslips
                .AsNoTracking()
                .Where(x => x.EmployeeUuid == employeeUuid && x.DeletedAt == null)
                .OrderByDescending(x => x.CreatedAt)
                .Take(5)
                .ToListAsync();

            notifications.AddRange(payslips.Select(p => new NotificationFeedItemDTO
            {
                Id = $"payslip:{p.Uuid}:available",
                Type = "Colilla",
                Title = "Nueva colilla disponible",
                Message = $"Tu colilla del {p.CreatedAt:dd/MM/yyyy} está disponible para descarga.",
                CreatedAt = p.CreatedAt,
                Link = "/mis-colillas"
            }));

            return notifications.OrderByDescending(x => x.CreatedAt).ToList();
        }

        private async Task<List<NotificationFeedItemDTO>> GetDirectorFeed(Guid directorEmployeeUuid)
        {
            var director = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Uuid == directorEmployeeUuid && x.DeletedAt == null);

            if (director is null)
            {
                return [];
            }

            var query = _db.LeaveRequests
                .AsNoTracking()
                .Include(x => x.EmployeeUu).ThenInclude(e => e.PersonUu)
                .Include(x => x.EmployeeUu).ThenInclude(e => e.DepartmentUu)
                .Include(x => x.LeaveTypeUu)
                .Where(x => x.DeletedAt == null && x.Status == EntitiesStatus.Pending)
                .Where(x => x.EmployeeUuid != directorEmployeeUuid);

            if (director.DepartmentUuid.HasValue)
            {
                query = query.Where(x => x.EmployeeUu.DepartmentUuid == director.DepartmentUuid);
            }
            else
            {
                query = query.Where(x => x.EmployeeUu.CompanyUuid == director.CompanyUuid);
            }

            var requests = await query
                .OrderByDescending(x => x.CreatedAt)
                .Take(30)
                .ToListAsync();

            return requests.Select(r => new NotificationFeedItemDTO
            {
                Id = $"approval:{r.Uuid}:pending",
                Type = "Aprobacion",
                Title = $"Solicitud pendiente de {r.EmployeeUu.PersonUu.FirstName} {r.EmployeeUu.PersonUu.LastName}",
                Message = $"{r.LeaveTypeUu.Name} del {r.StartDate:dd/MM/yyyy} al {r.EndDate:dd/MM/yyyy}.",
                CreatedAt = r.CreatedAt,
                Link = "/aprobaciones"
            }).ToList();
        }

        private async Task<List<NotificationFeedItemDTO>> GetHrAdminFeed(Guid employeeUuid)
        {
            var actor = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Uuid == employeeUuid && x.DeletedAt == null);

            if (actor is null)
            {
                return [];
            }

            var pending = await _db.LeaveRequests
                .AsNoTracking()
                .Include(x => x.EmployeeUu).ThenInclude(e => e.PersonUu)
                .Include(x => x.LeaveTypeUu)
                .Where(x => x.DeletedAt == null && x.Status == EntitiesStatus.Pending)
                .Where(x => x.EmployeeUu.CompanyUuid == actor.CompanyUuid)
                .OrderByDescending(x => x.CreatedAt)
                .Take(20)
                .ToListAsync();

            return pending.Select(r => new NotificationFeedItemDTO
            {
                Id = $"hr:{r.Uuid}:pending",
                Type = "Solicitud",
                Title = "Solicitud pendiente en revisión",
                Message = $"{r.EmployeeUu.PersonUu.FirstName} {r.EmployeeUu.PersonUu.LastName} - {r.LeaveTypeUu.Name}",
                CreatedAt = r.CreatedAt,
                Link = "/reportes"
            }).ToList();
        }
    }
}
