using Aplicacion.DTOs.Employee;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace Aplicacion.UseCases
{
    public class WorkScheduleUseCase
    {
        private readonly TFGContext _db;

        public WorkScheduleUseCase(TFGContext db)
        {
            _db = db;
        }


        public async Task<List<WorkSchedule>> GetAll()
        {
            return await _db.WorkSchedules
                .AsNoTracking()
                .Where(ws => ws.DeletedAt == null)
                .OrderBy(ws => ws.Name)
                .ToListAsync();
        }

        public async Task<WorkSchedule?> GetByUuid(Guid uuid)
        {
            return await _db.WorkSchedules
                .AsNoTracking()
                .FirstOrDefaultAsync(ws =>
                    ws.Uuid == uuid &&
                    ws.DeletedAt == null);
        }


        public async Task<WorkSchedule> Create(UpsertWorkScheduleDTO dto)
        {
            Validate(dto);

            var schedule = new WorkSchedule
            {
                Uuid = Guid.CreateVersion7(),
                Name = dto.Name,
                WeeklyHours = dto.WeeklyHours,
                DayStart = dto.DayStart,
                DayEnd = dto.DayEnd,
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow
            };

            _db.WorkSchedules.Add(schedule);
            await _db.SaveChangesAsync();

            return schedule;
        }


        public async Task<bool> Update(Guid uuid, UpsertWorkScheduleDTO dto)
        {
            Validate(dto);

            var affected = await _db.WorkSchedules
                .Where(ws =>
                    ws.Uuid == uuid &&
                    ws.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(w => w.Name, dto.Name)
                    .SetProperty(w => w.WeeklyHours, dto.WeeklyHours)
                    .SetProperty(w => w.DayStart, dto.DayStart)
                    .SetProperty(w => w.DayEnd, dto.DayEnd)
                    .SetProperty(w => w.Notes, dto.Notes)
                    .SetProperty(w => w.UpdatedAt, DateTime.UtcNow)
                );

            return affected == 1;
        }

        public async Task<bool> Delete( Guid uuid, ClaimsPrincipal principal)
        {
            var inUse = await _db.EmploymentContracts
                .AnyAsync(c =>
                    c.WorkScheduleUuid == uuid &&
                    c.Status == EntitiesStatus.Active &&
                    c.DeletedAt == null);

            if (inUse)
                return false;

            var affected = await _db.WorkSchedules
                .Where(ws =>
                    ws.Uuid == uuid &&
                    ws.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(w => w.DeletedAt, DateTime.UtcNow)
                    .SetProperty(w => w.DeletedBy, principal.GetPersonId().ToString())
                );

            return affected == 1;
        }


        public async Task<WorkSchedule> CreateIfNotExists(string name, decimal weeklyHours, TimeOnly start, TimeOnly end, string? notes = null)
        {
            var exists = await _db.WorkSchedules.AnyAsync(w => w.Name == name);
            if (exists)
                return await _db.WorkSchedules.FirstAsync(w => w.Name == name);

            var schedule = new WorkSchedule
            {
                Uuid = Guid.CreateVersion7(),
                Name = name,
                WeeklyHours = weeklyHours,
                DayStart = start,
                DayEnd = end,
                Notes = notes,
                CreatedAt = DateTime.UtcNow
            };

            _db.WorkSchedules.Add(schedule);
            await _db.SaveChangesAsync();

            return schedule;
        }

        /// <summary>
        /// metodo para obtener un horario por su nombre
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public async Task<WorkSchedule> GetByName(string name)
        {
            return await _db.WorkSchedules
                .FirstAsync(w => w.Name == name);
        }

        /// <summary>
        /// Valida los datos del DTO
        /// </summary>
        /// <param name="dto"></param>
        /// <exception cref="ArgumentException"></exception>
        private static void Validate(UpsertWorkScheduleDTO dto)
        {
            if (dto.WeeklyHours <= 0)
                throw new ArgumentException("Las horas semanales deben ser mayores a 0");

            if (dto.DayStart >= dto.DayEnd)
                throw new ArgumentException("La hora de inicio debe ser menor a la de fin");
        }
    }
}
