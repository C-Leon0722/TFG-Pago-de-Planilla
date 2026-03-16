using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Aplicacion.Tests;

public class BonusUseCaseTests
{
    [Fact]
    public async Task CalculateAsync_ShouldExcludeCollaboratorsHiredAfterPeriodEnd()
    {
        await using var db = BuildContext();

        var company = new Company
        {
            Uuid = Guid.NewGuid(),
            Name = "KAI",
            LegalId = "3101111111",
            CountryCode = "CR",
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        var validPerson = new Person
        {
            Uuid = Guid.NewGuid(),
            NationalId = "111111111",
            FirstName = "Colaborador",
            LastName = "Valido",
            Email = "valido@kai.cr",
            CreatedAt = DateTime.UtcNow
        };

        var futurePerson = new Person
        {
            Uuid = Guid.NewGuid(),
            NationalId = "222222222",
            FirstName = "Colaborador",
            LastName = "Futuro",
            Email = "futuro@kai.cr",
            CreatedAt = DateTime.UtcNow
        };

        var validEmployee = new Employee
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = company.Uuid,
            PersonUuid = validPerson.Uuid,
            HireDate = new DateOnly(2024, 10, 1),
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        var futureEmployee = new Employee
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = company.Uuid,
            PersonUuid = futurePerson.Uuid,
            HireDate = new DateOnly(2025, 12, 1),
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        db.Companies.Add(company);
        db.People.AddRange(validPerson, futurePerson);
        db.Employees.AddRange(validEmployee, futureEmployee);

        db.Payslips.Add(new Payslip
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = validEmployee.Uuid,
            PayrollRunUuid = Guid.NewGuid(),
            GrossEarnings = 1_200_000m,
            TotalDeductions = 0m,
            CreatedAt = new DateTime(2025, 5, 15, 12, 0, 0, DateTimeKind.Utc)
        });

        db.Payslips.Add(new Payslip
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = futureEmployee.Uuid,
            PayrollRunUuid = Guid.NewGuid(),
            GrossEarnings = 900_000m,
            TotalDeductions = 0m,
            CreatedAt = new DateTime(2025, 10, 15, 12, 0, 0, DateTimeKind.Utc)
        });

        await db.SaveChangesAsync();

        var useCase = new BonusUseCase(db);
        var result = await useCase.CalculateAsync(new CalculateBonusRequest
        {
            CompanyUuid = company.Uuid,
            Year = 2025,
            OnlyActiveEmployees = true
        });

        Assert.Single(result);
        Assert.Equal(validEmployee.Uuid, result[0].EmployeeUuid);
    }

    [Fact]
    public async Task ListAsync_ShouldExcludeCollaboratorsHiredAfterPeriodEnd()
    {
        await using var db = BuildContext();

        var company = new Company
        {
            Uuid = Guid.NewGuid(),
            Name = "KAI",
            LegalId = "3101111111",
            CountryCode = "CR",
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        var validPerson = new Person
        {
            Uuid = Guid.NewGuid(),
            NationalId = "333333333",
            FirstName = "Colaborador",
            LastName = "Uno",
            Email = "uno@kai.cr",
            CreatedAt = DateTime.UtcNow
        };

        var futurePerson = new Person
        {
            Uuid = Guid.NewGuid(),
            NationalId = "444444444",
            FirstName = "Colaborador",
            LastName = "Dos",
            Email = "dos@kai.cr",
            CreatedAt = DateTime.UtcNow
        };

        var validEmployee = new Employee
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = company.Uuid,
            PersonUuid = validPerson.Uuid,
            HireDate = new DateOnly(2024, 1, 1),
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        var futureEmployee = new Employee
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = company.Uuid,
            PersonUuid = futurePerson.Uuid,
            HireDate = new DateOnly(2025, 12, 10),
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        db.Companies.Add(company);
        db.People.AddRange(validPerson, futurePerson);
        db.Employees.AddRange(validEmployee, futureEmployee);

        db.BonusRecords.Add(new BonusRecord
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = validEmployee.Uuid,
            Year = 2025,
            PeriodStart = new DateOnly(2024, 12, 1),
            PeriodEnd = new DateOnly(2025, 11, 30),
            BaseAmount = 1_000_000m,
            BonusAmount = 83_333.33m
        });

        db.BonusRecords.Add(new BonusRecord
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = futureEmployee.Uuid,
            Year = 2025,
            PeriodStart = new DateOnly(2024, 12, 1),
            PeriodEnd = new DateOnly(2025, 11, 30),
            BaseAmount = 500_000m,
            BonusAmount = 41_666.67m
        });

        await db.SaveChangesAsync();

        var useCase = new BonusUseCase(db);
        var result = await useCase.ListAsync(company.Uuid, 2025);

        Assert.Single(result);
        Assert.Equal(validEmployee.Uuid, result[0].EmployeeUuid);
    }

    private static TFGContext BuildContext()
    {
        var options = new DbContextOptionsBuilder<TFGContext>()
            .UseInMemoryDatabase($"bonus-tests-{Guid.NewGuid()}")
            .Options;

        return new TFGContext(options);
    }
}
