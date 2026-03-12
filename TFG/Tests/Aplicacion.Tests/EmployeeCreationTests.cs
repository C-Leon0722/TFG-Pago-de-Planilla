using Aplicacion.DTOs.Employee;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Aplicacion.Tests;

public class EmployeeCreationTests
{
    [Fact]
    public async Task CreateEmployee_ShouldCreateEmployee_AndMandatoryDeductions()
    {
        // Arrange: se prepara un colaborador válido y los tipos de deducción obligatorios.
        await using var db = BuildContext();

        var company = new Company
        {
            Uuid = Guid.NewGuid(),
            Name = "KAI",
            LegalId = "3101111111",
            CountryCode = "CR",
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow
        };

        var person = new Person
        {
            Uuid = Guid.NewGuid(),
            NationalId = "123456789",
            FirstName = "Maria",
            LastName = "Gomez",
            Email = "maria@kai.cr",
            CreatedAt = DateTime.UtcNow
        };

        db.Companies.Add(company);
        db.People.Add(person);

        db.DeductionTypes.AddRange(
            new DeductionType { Uuid = Guid.NewGuid(), Code = "CCSS_SEM", Name = "CCSS SEM", Scope = "EMPLOYEE", CreatedAt = DateTime.UtcNow },
            new DeductionType { Uuid = Guid.NewGuid(), Code = "CCSS_IVM", Name = "CCSS IVM", Scope = "EMPLOYEE", CreatedAt = DateTime.UtcNow },
            new DeductionType { Uuid = Guid.NewGuid(), Code = "BANCO_POPULAR_EMP", Name = "Banco Popular", Scope = "EMPLOYEE", CreatedAt = DateTime.UtcNow },
            new DeductionType { Uuid = Guid.NewGuid(), Code = "RENTA", Name = "Renta", Scope = "EMPLOYEE", CreatedAt = DateTime.UtcNow }
        );

        await db.SaveChangesAsync();

        var useCase = new EmployeeUseCase(db);

        var dto = new UpsertEmployeeDTO
        {
            CompanyUuid = company.Uuid,
            PersonUuid = person.Uuid,
            HireDate = DateOnly.FromDateTime(DateTime.UtcNow.Date),
            Status = EntitiesStatus.Active
        };

        // Act
        var created = await useCase.CreateEmployee(dto);

        // Assert: el colaborador se crea y se agregan 4 deducciones obligatorias.
        Assert.NotEqual(Guid.Empty, created.Uuid);

        var deductions = await db.EmployeeDeductions
            .Where(x => x.EmployeeUuid == created.Uuid)
            .ToListAsync();

        Assert.Equal(4, deductions.Count);
    }

    [Fact]
    public async Task CreateEmployee_WhenHireDateIsFuture_ShouldThrowArgumentException()
    {
        // Arrange
        await using var db = BuildContext();

        var useCase = new EmployeeUseCase(db);

        var dto = new UpsertEmployeeDTO
        {
            CompanyUuid = Guid.NewGuid(),
            PersonUuid = Guid.NewGuid(),
            HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
            Status = EntitiesStatus.Active
        };

        // Act + Assert: no se permite crear colaboradores con fecha futura de ingreso.
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.CreateEmployee(dto));
    }

    private static TFGContext BuildContext()
    {
        var options = new DbContextOptionsBuilder<TFGContext>()
            .UseInMemoryDatabase($"employee-tests-{Guid.NewGuid()}")
            .Options;

        return new TFGContext(options);
    }
}
