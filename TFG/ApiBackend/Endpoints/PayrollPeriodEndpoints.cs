using Aplicacion.DTOs.Payrolls;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints
{
    public static class PayrollPeriodEndpoints
    {
        public static void MapPayrollPeriodEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/payroll-periods")
                              .WithTags(nameof(PayrollPeriod));

            group.MapGet("/", async (TFGContext db) =>
                Results.Ok(await db.PayrollPeriods.AsNoTracking().OrderByDescending(x => x.StartDate).ToListAsync()));

            group.MapGet("/mine", async (ClaimsPrincipal principal, TFGContext db) =>
            {
                var companyUuid = principal.GetAccountCompany();
                var calendar = await EnsureBiweeklyCalendarAsync(db, companyUuid);
                await EnsureBiweeklyPeriodsAsync(db, calendar.Uuid);

                var periods = await db.PayrollPeriods
                    .AsNoTracking()
                    .Where(p => p.CalendarUuid == calendar.Uuid && p.DeletedAt == null)
                    .OrderByDescending(p => p.StartDate)
                    .ToListAsync();

                return Results.Ok(periods);
            })
            .RequireAuthorization();

            group.MapGet("/calendar/{calendarUuid:guid}", async (Guid calendarUuid, PayrollPeriodUseCase payrollPeriodUseCase) =>
                Results.Ok(await payrollPeriodUseCase.GetByCalendar(calendarUuid)));

            group.MapGet("/{uuid:guid}", async (Guid uuid, PayrollPeriodUseCase payrollPeriodUseCase) =>
            {
                var result = await payrollPeriodUseCase.GetByUuid(uuid);
                return result is PayrollPeriod pp ? Results.Ok(pp) : Results.NotFound();
            });

            group.MapPost("/", async (CreatePayrollPeriodDTO dto, PayrollPeriodUseCase payrollPeriodUseCase) =>
            {
                var result = await payrollPeriodUseCase.Create(dto);
                return Results.Created($"/api/payroll-periods/{result.Uuid}", result);
            });

            group.MapPut("/{uuid:guid}", async (Guid uuid, CreatePayrollPeriodDTO dto, PayrollPeriodUseCase payrollPeriodUseCase) =>
                await payrollPeriodUseCase.Update(uuid, dto) ? Results.Ok() : Results.NotFound());

            group.MapDelete("/{uuid:guid}", async (Guid uuid, ClaimsPrincipal principal, PayrollPeriodUseCase payrollPeriodUseCase) =>
                await payrollPeriodUseCase.Delete(uuid, principal) ? Results.Ok() : Results.NotFound());
        }

        private static async Task<PayrollCalendar> EnsureBiweeklyCalendarAsync(TFGContext db, Guid companyUuid)
        {
            var calendar = await db.PayrollCalendars
                .FirstOrDefaultAsync(c => c.CompanyUuid == companyUuid && c.DeletedAt == null && c.Frequency == "BIWEEKLY");

            if (calendar is not null)
                return calendar;

            calendar = new PayrollCalendar
            {
                Uuid = Guid.CreateVersion7(),
                CompanyUuid = companyUuid,
                Frequency = "BIWEEKLY",
                CutoffDay = 14,
                PayDay = 15,
                BonusStartMonth = 12,
                BonusStartDay = 1,
                BonusEndMonth = 11,
                BonusEndDay = 30,
                CreatedAt = DateTime.UtcNow
            };

            db.PayrollCalendars.Add(calendar);
            await db.SaveChangesAsync();
            return calendar;
        }

        private static async Task EnsureBiweeklyPeriodsAsync(TFGContext db, Guid calendarUuid)
        {
            var calendarCompany = await db.PayrollCalendars
                .Where(c => c.Uuid == calendarUuid)
                .Select(c => c.CompanyUuid)
                .FirstAsync();

            var holidays = await db.Holidays
                .AsNoTracking()
                .Where(h => h.CompanyUuid == calendarCompany && h.DeletedAt == null)
                .Select(h => h.Date)
                .ToListAsync();
            var holidaySet = holidays.ToHashSet();

            var existing = await db.PayrollPeriods
                .Where(p => p.CalendarUuid == calendarUuid && p.DeletedAt == null)
                .ToListAsync();

            var existingKeys = existing
                .Select(p => $"{p.StartDate:yyyyMMdd}-{p.EndDate:yyyyMMdd}")
                .ToHashSet();

            var nextPeriodNo = existing.Any() ? existing.Max(p => p.PeriodNo) + 1 : 1;

            var today = DateOnly.FromDateTime(DateTime.Today);
            var current = GetCurrentBiweeklyPeriod(today);
            var next1 = GetNextBiweeklyPeriod(current.End);
            var next2 = GetNextBiweeklyPeriod(next1.End);

            var targetPeriods = new[] { current, next1, next2 };

            foreach (var target in targetPeriods)
            {
                var key = $"{target.Start:yyyyMMdd}-{target.End:yyyyMMdd}";
                if (existingKeys.Contains(key))
                    continue;

                var payDate = GetPayDateForPeriod(target.Start, holidaySet);

                db.PayrollPeriods.Add(new PayrollPeriod
                {
                    Uuid = Guid.CreateVersion7(),
                    CalendarUuid = calendarUuid,
                    PeriodNo = nextPeriodNo++,
                    StartDate = target.Start,
                    EndDate = target.End,
                    PayDate = payDate,
                    Status = EntitiesStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                });

                existingKeys.Add(key);
            }

            await db.SaveChangesAsync();
        }

        private static (DateOnly Start, DateOnly End) GetCurrentBiweeklyPeriod(DateOnly date)
        {
            var lastDay = DateTime.DaysInMonth(date.Year, date.Month);
            return date.Day <= 14
                ? (new DateOnly(date.Year, date.Month, 1), new DateOnly(date.Year, date.Month, 14))
                : (new DateOnly(date.Year, date.Month, 15), new DateOnly(date.Year, date.Month, lastDay));
        }

        private static (DateOnly Start, DateOnly End) GetNextBiweeklyPeriod(DateOnly currentEnd)
        {
            var nextDay = currentEnd.AddDays(1);
            return GetCurrentBiweeklyPeriod(nextDay);
        }

        private static DateOnly GetPayDateForPeriod(DateOnly periodStart, HashSet<DateOnly> holidays)
        {
            var payDay = periodStart.Day == 1 ? 14 : 28;
            var payDate = new DateOnly(periodStart.Year, periodStart.Month, payDay);
            return AdjustToPreviousBusinessDay(payDate, holidays);
        }

        private static DateOnly AdjustToPreviousBusinessDay(DateOnly date, HashSet<DateOnly> holidays)
        {
            var current = date;
            while (current.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || holidays.Contains(current))
            {
                current = current.AddDays(-1);
            }

            return current;
        }
    }
}
