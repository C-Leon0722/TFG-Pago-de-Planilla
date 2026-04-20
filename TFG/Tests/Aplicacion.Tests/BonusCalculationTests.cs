using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using FluentAssertions;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Aplicacion.Tests;

public class BonusCalculationTests
{
    [Fact]
    public async Task CalculateAsync_EmptyCompany_ShouldReturnEmptyList()
    {
        await using var db = BuildContext();

        var useCase = new BonusUseCase(db);
        var result = await useCase.CalculateAsync(new CalculateBonusRequest
        {
            CompanyUuid = Guid.NewGuid(),
            Year = 2025,
            OnlyActiveEmployees = true
        });

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task CalculateAsync_NullPayload_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new BonusUseCase(db);

        var act = () => useCase.CalculateAsync(null!);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Payload*");
    }

    [Fact]
    public async Task CalculateAsync_EmptyCompanyUuid_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new BonusUseCase(db);

        var act = () => useCase.CalculateAsync(new CalculateBonusRequest
        {
            CompanyUuid = Guid.Empty,
            Year = 2025
        });

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*CompanyUuid*");
    }

    [Theory]
    [InlineData(1800)]
    [InlineData(3100)]
    public async Task CalculateAsync_InvalidYear_ShouldThrow(int year)
    {
        await using var db = BuildContext();
        var useCase = new BonusUseCase(db);

        var act = () => useCase.CalculateAsync(new CalculateBonusRequest
        {
            CompanyUuid = Guid.NewGuid(),
            Year = year
        });

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Year*");
    }

    [Fact]
    public async Task CalculateAsync_WithPayslips_ShouldDivideBy12()
    {
        await using var db = BuildContext();

        var companyUuid = Guid.NewGuid();
        var personUuid = Guid.NewGuid();
        var employeeUuid = Guid.NewGuid();

        db.Companies.Add(new Company
        {
            Uuid = companyUuid, Name = "KAI", LegalId = "3101111111",
            CountryCode = "CR", Status = EntitiesStatus.Active, CreatedAt = DateTime.UtcNow
        });

        db.People.Add(new Person
        {
            Uuid = personUuid, NationalId = "123456789", FirstName = "Test",
            LastName = "Bonus", Email = "bonus@kai.cr", CreatedAt = DateTime.UtcNow
        });

        db.Employees.Add(new Employee
        {
            Uuid = employeeUuid, CompanyUuid = companyUuid, PersonUuid = personUuid,
            HireDate = new DateOnly(2024, 1, 1), Status = EntitiesStatus.Active, CreatedAt = DateTime.UtcNow
        });

        // Período aguinaldo 2025: dic 2024 - nov 2025
        db.Payslips.Add(new Payslip
        {
            Uuid = Guid.NewGuid(), EmployeeUuid = employeeUuid,
            PayrollRunUuid = Guid.NewGuid(), GrossEarnings = 6_000_000m,
            TotalDeductions = 0m, CreatedAt = new DateTime(2025, 6, 15, 12, 0, 0, DateTimeKind.Utc)
        });

        await db.SaveChangesAsync();

        var useCase = new BonusUseCase(db);
        var results = await useCase.CalculateAsync(new CalculateBonusRequest
        {
            CompanyUuid = companyUuid,
            Year = 2025,
            OnlyActiveEmployees = true
        });

        results.Should().HaveCount(1);
        results[0].BonusAmount.Should().Be(500_000m); // 6,000,000 / 12
        results[0].BaseAmount.Should().Be(6_000_000m);
    }

    [Fact]
    public async Task MarkAsPaidAsync_NonExistent_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new BonusUseCase(db);

        var act = () => useCase.MarkAsPaidAsync(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today));

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task MarkAsPaidAsync_AlreadyPaid_ShouldBeIdempotent()
    {
        await using var db = BuildContext();

        var record = new BonusRecord
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = Guid.NewGuid(),
            Year = 2025,
            PeriodStart = new DateOnly(2024, 12, 1),
            PeriodEnd = new DateOnly(2025, 11, 30),
            BaseAmount = 1_000_000m,
            BonusAmount = 83_333.33m,
            PaidAt = new DateOnly(2025, 12, 1)
        };

        db.BonusRecords.Add(record);
        await db.SaveChangesAsync();

        var useCase = new BonusUseCase(db);
        await useCase.MarkAsPaidAsync(record.Uuid, new DateOnly(2025, 12, 15));

        var updated = await db.BonusRecords.FirstAsync(r => r.Uuid == record.Uuid);
        updated.PaidAt.Should().Be(new DateOnly(2025, 12, 1)); // no cambió
    }

    private static TFGContext BuildContext()
    {
        var options = new DbContextOptionsBuilder<TFGContext>()
            .UseInMemoryDatabase($"bonus-calc-tests-{Guid.NewGuid()}")
            .Options;

        return new TFGContext(options);
    }
}
