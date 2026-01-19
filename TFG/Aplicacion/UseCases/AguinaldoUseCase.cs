using Aplicacion.DTOs.Employee;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.UseCases;

public sealed class AguinaldoUseCase
{
    private readonly TFGContext _db;

    public AguinaldoUseCase(TFGContext db)
    {
        _db = db;
    }

    public async Task<List<AguinaldoRecordResponse>> CalculateAsync(CalculateAguinaldoRequest req)
    {
        if (req is null) throw new ArgumentException("Payload requerido");
        if (req.CompanyUuid == Guid.Empty) throw new ArgumentException("CompanyUuid requerido");
        if (req.Year < 1900 || req.Year > 3000) throw new ArgumentException("Year inválido");

        // Rango: 1 Dic (año-1) -> 30 Nov (año)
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
            return new List<AguinaldoRecordResponse>();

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
        var existing = await _db.AguinaldoRecords
            .Where(a => employeeUuids.Contains(a.EmployeeUuid) && a.Year == req.Year)
            .ToListAsync();

        var existingMap = existing.ToDictionary(x => x.EmployeeUuid, x => x);

        var results = new List<AguinaldoRecordResponse>(employeeUuids.Count);

        foreach (var empUuid in employeeUuids)
        {
            baseMap.TryGetValue(empUuid, out var baseAmount);
            if (baseAmount < 0) baseAmount = 0;

            var aguinaldoAmount = decimal.Round(baseAmount / 12m, 2, MidpointRounding.AwayFromZero);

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
                record.AguinaldoAmount = aguinaldoAmount;

                results.Add(ToResponse(record));
            }
            else
            {
                var newRecord = new AguinaldoRecord
                {
                    Uuid = Guid.CreateVersion7(),
                    EmployeeUuid = empUuid,
                    Year = req.Year,
                    PeriodStart = periodStart,
                    PeriodEnd = periodEnd,
                    BaseAmount = baseAmount,
                    AguinaldoAmount = aguinaldoAmount,
                    PaidAt = null
                };

                _db.AguinaldoRecords.Add(newRecord);
                results.Add(ToResponse(newRecord));
            }
        }

        await _db.SaveChangesAsync();
        return results;
    }

    public async Task<List<AguinaldoRecordResponse>> ListAsync(Guid companyUuid, int year)
    {
        if (companyUuid == Guid.Empty) throw new ArgumentException("CompanyUuid requerido");
        if (year < 1900 || year > 3000) throw new ArgumentException("Year inválido");

        // Filtrar por empresa vía join con Employee (porque AguinaldoRecord no tiene CompanyUuid)
        var records = await _db.AguinaldoRecords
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

    public async Task MarkAsPaidAsync(Guid aguinaldoRecordUuid, DateOnly paidAt)
    {
        if (aguinaldoRecordUuid == Guid.Empty) throw new ArgumentException("Uuid requerido");

        var rec = await _db.AguinaldoRecords
            .SingleOrDefaultAsync(x => x.Uuid == aguinaldoRecordUuid);

        if (rec is null) throw new KeyNotFoundException("AguinaldoRecord no encontrado");

        if (rec.PaidAt is not null)
            return; // idempotente

        rec.PaidAt = paidAt;
        await _db.SaveChangesAsync();
    }

    private static AguinaldoRecordResponse ToResponse(AguinaldoRecord a) => new()
    {
        Uuid = a.Uuid,
        EmployeeUuid = a.EmployeeUuid,
        Year = a.Year,
        PeriodStart = a.PeriodStart,
        PeriodEnd = a.PeriodEnd,
        BaseAmount = a.BaseAmount,
        AguinaldoAmount = a.AguinaldoAmount,
        PaidAt = a.PaidAt
    };
}
