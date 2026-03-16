using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Aplicacion.Tests;

public class TerminationUseCaseTests
{
    [Fact]
    public async Task CalculateTermination_WhenNoEmployerLiabilityAndNoNotice_ShouldCalculateVacationOnly()
    {
        await using var db = BuildContext();

        var businessToday = GetBusinessTodayCostaRica();
        var employee = await SeedEmployeeWithActiveContract(db, businessToday.AddYears(-1), 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = businessToday,
            Reason = "SIMULACION",
            IsWithEmployerLiability = false,
            PayNotice = false
        };

        var result = await useCase.CalculateTermination(dto);

        Assert.Equal(0m, result.NoticePaid);
        Assert.Equal(0m, result.SeverancePaid);
        Assert.Equal(450_000m, result.UnusedVacationPaid);
        Assert.Equal(0m, result.ProportionalBonusPaid);
        Assert.Equal(450_000m, result.TotalSettlement);
    }

    [Fact]
    public async Task TerminateEmployee_WithEmployerLiabilityAndNotice()
    {
        await using var db = BuildContext();

        #region Add required data

        var businessToday = GetBusinessTodayCostaRica();
        var employee = await SeedEmployeeWithActiveContract(db, businessToday.AddMonths(-8), 900_000m);
        var account = new Account
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = employee.CompanyUuid,
            PersonUuid = employee.PersonUuid,
            EmployeeUuid = employee.Uuid,
            RoleUuid = Guid.NewGuid(),
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };
        db.Accounts.Add(account);
        await db.SaveChangesAsync();

        #endregion

        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = businessToday,
            Reason = "Cambios Internos",
            IsWithEmployerLiability = true,
            PayNotice = true
        };

        var termination = await useCase.TerminateEmployee(dto);

        Assert.NotEqual(Guid.Empty, termination.Uuid);
        Assert.Equal(450_000m, termination.NoticePaid);
        Assert.Equal(240_000m, termination.UnusedVacationPaid);
        Assert.Equal(420_000m, termination.SeverancePaid);

        var persistedEmployee = await db.Employees.FirstAsync(e => e.Uuid == employee.Uuid);
        var persistedContract = await db.EmploymentContracts.FirstAsync(c => c.EmployeeUuid == employee.Uuid);
        var persistedAccount = await db.Accounts.FirstAsync(a => a.EmployeeUuid == employee.Uuid);

        Assert.Equal(EntitiesStatus.Inactive, persistedEmployee.Status);
        Assert.Equal(EntitiesStatus.Inactive, persistedContract.Status);
        Assert.Equal(EntitiesStatus.Inactive, persistedAccount.Status);
    }

    [Fact]
    public async Task CalculateTermination_WithDateOlderThanYesterday_ShouldFail()
    {
        await using var db = BuildContext();

        var businessToday = GetBusinessTodayCostaRica();
        var employee = await SeedEmployeeWithActiveContract(db, businessToday.AddYears(-1), 900_000m);
        var useCase = new TerminationUseCase(db);

        var dto = new CreateTerminationDTO
        {
            EmployeeUuid = employee.Uuid,
            TerminationDate = businessToday.AddDays(-2),
            Reason = "SIMULACION",
            IsWithEmployerLiability = false,
            PayNotice = false
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => useCase.CalculateTermination(dto));
        Assert.Contains("hoy o ayer", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<Employee> SeedEmployeeWithActiveContract(TFGContext db, DateOnly hireDate, decimal baseSalary)
    {
        var company = new Company
        {
            Uuid = Guid.NewGuid(),
            Name = "KAI",
            LegalId = Guid.NewGuid().ToString("N"),
            CountryCode = "CR",
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        var person = new Person
        {
            Uuid = Guid.NewGuid(),
            NationalId = Guid.NewGuid().ToString("N")[..9],
            FirstName = "Test",
            LastName = "Termination",
            Email = $"termination-{Guid.NewGuid():N}@kai.cr",
            CreatedAt = DateTime.UtcNow
        };

        var employee = new Employee
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = company.Uuid,
            PersonUuid = person.Uuid,
            HireDate = hireDate,
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        var contract = new EmploymentContract
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = employee.Uuid,
            StartDate = hireDate,
            SalaryType = "MONTHLY",
            BaseSalary = baseSalary,
            PayFrequency = "BIWEEKLY",
            Currency = "CRC",
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        db.Companies.Add(company);
        db.People.Add(person);
        db.Employees.Add(employee);
        db.EmploymentContracts.Add(contract);
        await db.SaveChangesAsync();

        return employee;
    }

    private static DateOnly GetBusinessTodayCostaRica()
    {
        var utcNow = DateTime.UtcNow;

        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById("Central America Standard Time");
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, tz));
        }
        catch
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");
                return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, tz));
            }
            catch
            {
                return DateOnly.FromDateTime(utcNow);
            }
        }
    }

    private static TFGContext BuildContext()
    {
        var options = new DbContextOptionsBuilder<TFGContext>()
            .UseInMemoryDatabase($"termination-tests-{Guid.NewGuid()}")
            .Options;

        return new TFGContext(options);
    }
}
