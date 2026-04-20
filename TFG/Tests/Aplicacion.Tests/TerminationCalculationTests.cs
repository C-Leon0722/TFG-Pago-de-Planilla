using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using FluentAssertions;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Aplicacion.Tests;

public class TerminationCalculationTests
{
    #region Preaviso

    [Fact]
    public async Task CalculateTermination_LessThan3Months_NoPreaviso()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var employee = await SeedEmployee(db, today.AddMonths(-2), 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today,
            Reason = "Periodo prueba",
            IsWithEmployerLiability = true,
            PayNotice = true
        };

        var result = await useCase.CalculateTermination(dto);

        result.NoticePaid.Should().Be(0m);
        result.SeverancePaid.Should().Be(0m);
    }

    [Fact]
    public async Task CalculateTermination_Between3And6Months_7DaysPreaviso()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var employee = await SeedEmployee(db, today.AddMonths(-4), 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today,
            Reason = "Reestructuración",
            IsWithEmployerLiability = true,
            PayNotice = true
        };

        var result = await useCase.CalculateTermination(dto);

        // dailySalary = 900000 / 30 = 30000
        result.NoticePaid.Should().Be(30_000m * 7);
    }

    [Fact]
    public async Task CalculateTermination_MoreThan1Year_30DaysPreaviso()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var employee = await SeedEmployee(db, today.AddYears(-2), 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today,
            Reason = "Reestructuración",
            IsWithEmployerLiability = true,
            PayNotice = true
        };

        var result = await useCase.CalculateTermination(dto);

        result.NoticePaid.Should().Be(30_000m * 30);
    }

    #endregion

    #region Cesantía

    [Fact]
    public async Task CalculateTermination_1Year_Cesantia19Point5Days()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var employee = await SeedEmployee(db, today.AddYears(-1), 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today,
            Reason = "Reestructuración",
            IsWithEmployerLiability = true,
            PayNotice = false
        };

        var result = await useCase.CalculateTermination(dto);

        // 1 año = 19.5 días de cesantía
        result.SeverancePaid.Should().Be(30_000m * 19.5m);
    }

    [Fact]
    public async Task CalculateTermination_NoEmployerLiability_ZeroCesantia()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var employee = await SeedEmployee(db, today.AddYears(-3), 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today,
            Reason = "Renuncia",
            IsWithEmployerLiability = false,
            PayNotice = false
        };

        var result = await useCase.CalculateTermination(dto);

        result.SeverancePaid.Should().Be(0m);
    }

    #endregion

    #region Vacaciones no gozadas

    [Fact]
    public async Task CalculateTermination_LessThan350Days_1DayPerMonth()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var employee = await SeedEmployee(db, today.AddMonths(-6), 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today,
            Reason = "Test",
            IsWithEmployerLiability = false,
            PayNotice = false
        };

        var result = await useCase.CalculateTermination(dto);

        // 6 months * 1 day * 30000 = 180000
        result.UnusedVacationPaid.Should().Be(6 * 30_000m);
    }

    [Fact]
    public async Task CalculateTermination_MoreThan350Days_1Point25DaysPerMonth()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var employee = await SeedEmployee(db, today.AddYears(-2), 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today,
            Reason = "Test",
            IsWithEmployerLiability = false,
            PayNotice = false
        };

        var result = await useCase.CalculateTermination(dto);

        // 24 months * 1.25 * 30000 = 900000
        result.UnusedVacationPaid.Should().Be(24 * 1.25m * 30_000m);
    }

    #endregion

    #region Fondo de retiro

    [Fact]
    public async Task CalculateTermination_RetirementFund_3PercentMonthly()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var employee = await SeedEmployee(db, today.AddYears(-1), 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today,
            Reason = "Test",
            IsWithEmployerLiability = false,
            PayNotice = false
        };

        var result = await useCase.CalculateTermination(dto);

        // monthlySalary = 30000 * 30 = 900000, 12 meses, 3%
        result.RetirementFundPaid.Should().Be(Math.Round(900_000m * 0.03m * 12, 2));
    }

    #endregion

    #region Total

    [Fact]
    public async Task CalculateTermination_TotalIsSum()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var employee = await SeedEmployee(db, today.AddYears(-1), 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today,
            Reason = "Test",
            IsWithEmployerLiability = true,
            PayNotice = true
        };

        var result = await useCase.CalculateTermination(dto);

        var expectedTotal = result.NoticePaid + result.UnusedVacationPaid +
                           result.SeverancePaid + result.ProportionalBonusPaid +
                           result.RetirementFundPaid;

        result.TotalSettlement.Should().Be(expectedTotal);
    }

    #endregion

    #region Validaciones

    [Fact]
    public async Task CalculateTermination_InactiveEmployee_ShouldThrow()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var employee = await SeedEmployee(db, today.AddYears(-1), 900_000m);
        employee.Status = EntitiesStatus.Inactive;
        await db.SaveChangesAsync();

        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today,
            Reason = "Test",
            IsWithEmployerLiability = false,
            PayNotice = false
        };

        var act = () => useCase.CalculateTermination(dto);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*no válido*");
    }

    [Fact]
    public async Task CalculateTermination_DateBeforeHireDate_ShouldThrow()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var employee = await SeedEmployee(db, today, 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today.AddDays(-5),
            Reason = "Test",
            IsWithEmployerLiability = false,
            PayNotice = false
        };

        var act = () => useCase.CalculateTermination(dto);

        // Fallará por validación de fecha (hoy o ayer) o por fecha anterior a contratación
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task CalculateTermination_NoActiveContract_ShouldThrow()
    {
        await using var db = BuildContext();
        var today = GetBusinessToday();

        var company = new Company
        {
            Uuid = Guid.NewGuid(), Name = "KAI", LegalId = "3101111111",
            CountryCode = "CR", Status = EntitiesStatus.Active, CreatedAt = DateTime.UtcNow
        };

        var person = new Person
        {
            Uuid = Guid.NewGuid(), NationalId = "123456789", FirstName = "Test",
            LastName = "NoContract", Email = $"nocontract-{Guid.NewGuid():N}@kai.cr", CreatedAt = DateTime.UtcNow
        };

        var employee = new Employee
        {
            Uuid = Guid.NewGuid(), CompanyUuid = company.Uuid, PersonUuid = person.Uuid,
            HireDate = today.AddYears(-1), Status = EntitiesStatus.Active, CreatedAt = DateTime.UtcNow
        };

        db.Companies.Add(company);
        db.People.Add(person);
        db.Employees.Add(employee);
        await db.SaveChangesAsync();

        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = today,
            Reason = "Test",
            IsWithEmployerLiability = false,
            PayNotice = false
        };

        var act = () => useCase.CalculateTermination(dto);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*contrato activo*");
    }

    #endregion

    private static async Task<Employee> SeedEmployee(TFGContext db, DateOnly hireDate, decimal baseSalary)
    {
        var company = new Company
        {
            Uuid = Guid.NewGuid(), Name = "KAI", LegalId = Guid.NewGuid().ToString("N"),
            CountryCode = "CR", Status = EntitiesStatus.Active, CreatedAt = DateTime.UtcNow
        };

        var person = new Person
        {
            Uuid = Guid.NewGuid(), NationalId = Guid.NewGuid().ToString("N")[..9],
            FirstName = "Test", LastName = "Termination",
            Email = $"term-{Guid.NewGuid():N}@kai.cr", CreatedAt = DateTime.UtcNow
        };

        var employee = new Employee
        {
            Uuid = Guid.NewGuid(), CompanyUuid = company.Uuid, PersonUuid = person.Uuid,
            HireDate = hireDate, Status = EntitiesStatus.Active, CreatedAt = DateTime.UtcNow
        };

        var contract = new EmploymentContract
        {
            Uuid = Guid.NewGuid(), EmployeeUuid = employee.Uuid, StartDate = hireDate,
            SalaryType = "MONTHLY", BaseSalary = baseSalary, PayFrequency = "BIWEEKLY",
            Currency = "CRC", Status = EntitiesStatus.Active, CreatedAt = DateTime.UtcNow
        };

        db.Companies.Add(company);
        db.People.Add(person);
        db.Employees.Add(employee);
        db.EmploymentContracts.Add(contract);
        await db.SaveChangesAsync();

        return employee;
    }

    private static DateOnly GetBusinessToday()
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById("Central America Standard Time");
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));
        }
        catch
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");
                return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));
            }
            catch { return DateOnly.FromDateTime(DateTime.UtcNow); }
        }
    }

    private static TFGContext BuildContext()
    {
        var options = new DbContextOptionsBuilder<TFGContext>()
            .UseInMemoryDatabase($"termination-calc-tests-{Guid.NewGuid()}")
            .Options;

        return new TFGContext(options);
    }
}
