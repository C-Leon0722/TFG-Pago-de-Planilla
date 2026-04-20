using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using FluentAssertions;
using Infrastructura.Contexto;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Aplicacion.Tests;

public class EmployeeSoftDeleteTests
{
    [Fact]
    public async Task DeleteEmployee_ShouldSetDeletedAtAndStatus()
    {
        await using var db = BuildContext();

        var company = new Company
        {
            Uuid = Guid.NewGuid(), Name = "KAI", LegalId = "3101111111",
            CountryCode = "CR", Status = EntitiesStatus.Active, CreatedAt = DateTime.UtcNow
        };

        var person = new Person
        {
            Uuid = Guid.NewGuid(), NationalId = "123456789", FirstName = "Test",
            LastName = "Delete", Email = "delete@kai.cr", CreatedAt = DateTime.UtcNow
        };

        var employee = new Employee
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = company.Uuid,
            PersonUuid = person.Uuid,
            HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6)),
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        db.Companies.Add(company);
        db.People.Add(person);
        db.Employees.Add(employee);
        await db.SaveChangesAsync();

        var useCase = new EmployeeUseCase(db);

        var principal = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity(new[]
            {
                new System.Security.Claims.Claim("PersonId", Guid.NewGuid().ToString())
            }));

        var result = await useCase.DeleteEmployee(employee.Uuid, principal);

        result.Should().BeTrue();

        // ExecuteUpdate opera a nivel DB; recargar la entidad
        var deleted = await db.Employees.AsNoTracking().FirstAsync(e => e.Uuid == employee.Uuid);
        deleted.DeletedAt.Should().NotBeNull();
        deleted.Status.Should().Be(EntitiesStatus.Deleted);
    }

    [Fact]
    public async Task UpdateEmployeeStatus_ShouldChangeStatus()
    {
        await using var db = BuildContext();

        var company = new Company
        {
            Uuid = Guid.NewGuid(), Name = "KAI", LegalId = "3101222222",
            CountryCode = "CR", Status = EntitiesStatus.Active, CreatedAt = DateTime.UtcNow
        };

        var person = new Person
        {
            Uuid = Guid.NewGuid(), NationalId = "987654321", FirstName = "Test",
            LastName = "Status", Email = "status@kai.cr", CreatedAt = DateTime.UtcNow
        };

        var employee = new Employee
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = company.Uuid,
            PersonUuid = person.Uuid,
            HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6)),
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        db.Companies.Add(company);
        db.People.Add(person);
        db.Employees.Add(employee);
        await db.SaveChangesAsync();

        var useCase = new EmployeeUseCase(db);
        var result = await useCase.UpdateEmployeeStatus(employee.Uuid, EntitiesStatus.Suspended);

        result.Should().BeTrue();

        // ExecuteUpdate opera a nivel DB; recargar la entidad
        var updated = await db.Employees.AsNoTracking().FirstAsync(e => e.Uuid == employee.Uuid);
        updated.Status.Should().Be(EntitiesStatus.Suspended);
    }

    [Fact]
    public async Task UpdateEmployee_FutureHireDate_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new EmployeeUseCase(db);

        var dto = new UpsertEmployeeDTO
        {
            CompanyUuid = Guid.NewGuid(),
            PersonUuid = Guid.NewGuid(),
            HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
            Status = EntitiesStatus.Active
        };

        var act = () => useCase.UpdateEmployee(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*fecha de ingreso*futura*");
    }

    private static TFGContext BuildContext()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<TFGContext>()
            .UseSqlite(connection)
            .Options;

        var context = new TFGContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
