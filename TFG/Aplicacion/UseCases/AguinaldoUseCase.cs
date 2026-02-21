using Aplicacion.DTOs.Employee;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.UseCases;

public sealed class BonusUseCase
{
    private readonly TFGContext _db;

    public BonusUseCase(TFGContext db)
    {
        _db = db;
    }

    public async Task<List<BonusRecordResponse>> CalculateAsync(CalculateBonusRequest req)
    {
        if (req is null) throw new ArgumentException("Payload requerido");
        if (req.CompanyUuid == Guid.Empty) throw new ArgumentException("CompanyUuid requerido");
        if (req.Year < 1900 || req.Year > 3000) throw new ArgumentException("Year inválido");

        var periodStart = new DateOnly(req.Year - 1, 12, 1);
        var periodEnd = new DateOnly(req.Year, 11, 30);

        var employeesQuery = _db.Employees
            .AsNoTracking()
            .Where(e => e.CompanyUuid == req.CompanyUuid && e.DeletedAt == null);

        if (req.OnlyActiveEmployees)
            employeesQuery = employeesQuery.Where(e => e.Status == "ACTIVE");

        var employeeUuids = await employeesQuery
            .Select(e => e.Uuid)
            .ToListAsync();

        if (employeeUuids.Count == 0)
            return new List<BonusRecordResponse>();

        // Con DateOnly -> DateTime para filtrar por CreatedAt del Payslip
        var startDt = periodStart.ToDateTime(TimeOnly.MinValue);
        var endDt = periodEnd.ToDateTime(TimeOnly.MaxValue);

        // OJO: en tu sistema el campo es GrossEarnings (no GrossSalary)
        var baseByEmployee = await _db.Payslips
            .AsNoTracking()
            .Where(p => employeeUuids.Contains(p.EmployeeUuid))
            .Where(p => p.CreatedAt >= startDt && p.CreatedAt <= endDt)
            .GroupBy(p => p.EmployeeUuid)
            .Select(g => new
            {
                EmployeeUuid = g.Key,
                Base = g.Sum(x => x.GrossEarnings)
            })
            .ToListAsync();

        var baseMap = baseByEmployee.ToDictionary(x => x.EmployeeUuid, x => x.Base);

        // Records existentes del año
        var existing = await _db.BonusRecords
            .Where(a => employeeUuids.Contains(a.EmployeeUuid) && a.Year == req.Year)
            .ToListAsync();

        var existingMap = existing.ToDictionary(x => x.EmployeeUuid, x => x);

        var results = new List<BonusRecordResponse>(employeeUuids.Count);

        foreach (var empUuid in employeeUuids)
        {
            baseMap.TryGetValue(empUuid, out var baseAmount);
            if (baseAmount < 0) baseAmount = 0;

            var bonusAmount = decimal.Round(baseAmount / 12m, 2, MidpointRounding.AwayFromZero);

            if (existingMap.TryGetValue(empUuid, out var record))
            {
                // Si está pagado, no lo tocamos para no dañar histórico
                if (record.PaidAt is not null)
                {
                    results.Add(ToResponse(record));
                    continue;
                }

                // Actualizable (no pagado)
                record.PeriodStart = periodStart;
                record.PeriodEnd = periodEnd;
                record.BaseAmount = baseAmount;
                record.BonusAmount = bonusAmount;

                results.Add(ToResponse(record));
            }
            else
            {
                var newRecord = new BonusRecord
                {
                    Uuid = Guid.CreateVersion7(),
                    EmployeeUuid = empUuid,
                    Year = req.Year,
                    PeriodStart = periodStart,
                    PeriodEnd = periodEnd,
                    BaseAmount = baseAmount,
                    BonusAmount = bonusAmount,
                    PaidAt = null
                };

                _db.BonusRecords.Add(newRecord);
                results.Add(ToResponse(newRecord));
            }
        }

        await _db.SaveChangesAsync();
        return results;
    }

    public async Task<List<BonusRecordResponse>> ListAsync(Guid companyUuid, int year)
    {
        if (companyUuid == Guid.Empty) throw new ArgumentException("CompanyUuid requerido");
        if (year < 1900 || year > 3000) throw new ArgumentException("Year inválido");

        // Filtrar por empresa vía join con Employee (porque BonusRecord no tiene CompanyUuid)
        var records = await _db.BonusRecords
            .AsNoTracking()
            .Where(a => a.Year == year)
            .Join(_db.Employees.AsNoTracking().Where(e => e.CompanyUuid == companyUuid && e.DeletedAt == null),
                  a => a.EmployeeUuid,
                  e => e.Uuid,
                  (a, e) => a)
            .OrderBy(a => a.EmployeeUuid) // No hay CreatedAt, así que orden estable
            .ToListAsync();

        return records.Select(ToResponse).ToList();
    }

    public async Task MarkAsPaidAsync(Guid bonusRecordUuid, DateOnly paidAt)
    {
        if (bonusRecordUuid == Guid.Empty) throw new ArgumentException("Uuid requerido");

        var rec = await _db.BonusRecords
            .SingleOrDefaultAsync(x => x.Uuid == bonusRecordUuid);

        if (rec is null) throw new KeyNotFoundException("BonusRecord no encontrado");

        if (rec.PaidAt is not null)
            return; // idempotente

        rec.PaidAt = paidAt;
        await _db.SaveChangesAsync();
    }

    private static BonusRecordResponse ToResponse(BonusRecord a) => new()
    {
        Uuid = a.Uuid,
        EmployeeUuid = a.EmployeeUuid,
        Year = a.Year,
        PeriodStart = a.PeriodStart,
        PeriodEnd = a.PeriodEnd,
        BaseAmount = a.BaseAmount,
        BonusAmount = a.BonusAmount,
        PaidAt = a.PaidAt
    };
}
