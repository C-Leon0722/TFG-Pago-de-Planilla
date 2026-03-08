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
            var normalizedDays = ValidateAndNormalize(dto);

            var schedule = new WorkSchedule
            {
                Uuid = Guid.CreateVersion7(),
                Name = dto.Name,
                WeeklyHours = dto.WeeklyHours,
                DayStart = dto.DayStart,
                DayEnd = dto.DayEnd,
                DaysOfWeek = normalizedDays,
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow
            };

            _db.WorkSchedules.Add(schedule);
            await _db.SaveChangesAsync();

            return schedule;
        }


        public async Task<bool> Update(Guid uuid, UpsertWorkScheduleDTO dto)
        {
            var normalizedDays = ValidateAndNormalize(dto);

            var affected = await _db.WorkSchedules
                .Where(ws =>
                    ws.Uuid == uuid &&
                    ws.DeletedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(w => w.Name, dto.Name)
                    .SetProperty(w => w.WeeklyHours, dto.WeeklyHours)
                    .SetProperty(w => w.DayStart, dto.DayStart)
                    .SetProperty(w => w.DayEnd, dto.DayEnd)
                    .SetProperty(w => w.DaysOfWeek, normalizedDays)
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


        public async Task<WorkSchedule> CreateIfNotExists(string name, decimal weeklyHours, TimeOnly start, TimeOnly end, string? notes = null, string? daysOfWeek = null)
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
                DaysOfWeek = string.IsNullOrWhiteSpace(daysOfWeek) ? "L,Ma,Mi,J,V" : daysOfWeek,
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
            var schedule = await _db.WorkSchedules
                .AsNoTracking()
                .FirstOrDefaultAsync(w => w.Name == name && w.DeletedAt == null);

            if (schedule is null)
                throw new ArgumentException($"No existe un horario con el nombre '{name}'.");

            return schedule;
        }

        /// <summary>
        /// Valida los datos del DTO
        /// </summary>
        /// <param name="dto"></param>
        /// <exception cref="ArgumentException"></exception>
        private static string ValidateAndNormalize(UpsertWorkScheduleDTO dto)
        {
            if (dto.WeeklyHours <= 0)
                throw new ArgumentException("Las horas semanales deben ser mayores a 0");

            var dayHours = GetDailyHours(dto.DayStart, dto.DayEnd);
            if (dayHours <= 0)
                throw new ArgumentException("Las horas del horario deben ser mayores a 0");

            var normalizedDays = NormalizeDaysOfWeek(dto.DaysOfWeek);
            var totalExpectedHours = dayHours * normalizedDays.Split(',', StringSplitOptions.RemoveEmptyEntries).Length;

            if (Math.Round(totalExpectedHours, 2) != Math.Round(dto.WeeklyHours, 2))
                throw new ArgumentException("Las horas semanales deben ser iguales a (horas por día x cantidad de días laborables)");

            return normalizedDays;
        }

        private static decimal GetDailyHours(TimeOnly dayStart, TimeOnly dayEnd)
        {
            var start = dayStart.ToTimeSpan();
            var end = dayEnd.ToTimeSpan();
            var duration = end - start;
            if (duration < TimeSpan.Zero)
                duration += TimeSpan.FromHours(24);

            return (decimal)duration.TotalHours;
        }

        private static string NormalizeDaysOfWeek(string? rawDays)
        {
            if (string.IsNullOrWhiteSpace(rawDays))
                throw new ArgumentException("Debes seleccionar al menos un día laborable");

            var validOrder = new[] { "L", "Ma", "Mi", "J", "V", "S", "D" };
            var set = rawDays
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => validOrder.Contains(x))
                .Distinct()
                .ToHashSet();

            if (set.Count == 0)
                throw new ArgumentException("Debes seleccionar al menos un día laborable");

            return string.Join(',', validOrder.Where(set.Contains));
        }
    }
}
