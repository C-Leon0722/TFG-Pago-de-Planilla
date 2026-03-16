using Aplicacion.DTOs.Login;
using Aplicacion.Services;
using Dominio.Entidades;
using Infrastructura.Contexto;
using Infrastructura.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Aplicacion.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task Login_WithValidCredentials()
    {
       
        await using var db = BuildContext();

        #region Add Neccesary Data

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
            FirstName = "Ana",
            LastName = "Lopez",
            Email = "ana@kai.cr",
            Phone = "88888888",
            CreatedAt = DateTime.UtcNow
        };

        var role = new Role
        {
            Uuid = Guid.NewGuid(),
            Name = "RRHH",
            Level = 2,
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow
        };

        var employee = new Employee
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = company.Uuid,
            PersonUuid = person.Uuid,
            HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-20)),
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow
        };

        var account = new Account
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = company.Uuid,
            PersonUuid = person.Uuid,
            EmployeeUuid = employee.Uuid,
            RoleUuid = role.Uuid,
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow,
            PersonUu = person,
            RoleUu = role
        };

        var (hashed, salt) = Encript.EncriptPassword("Secreta123");

        var credential = new AccountCredential
        {
            Uuid = Guid.NewGuid(),
            AccountUuid = account.Uuid,
            Password = hashed,
            Salt = salt,
            CreatedAt = DateTime.UtcNow
        };

        var token = new AccountToken
        {
            Uuid = Guid.NewGuid(),
            AccountUuid = account.Uuid,
            RefreshToken = "seed-refresh-token",
            RefreshTokenExpiration = DateTime.UtcNow.AddDays(1),
            TokenVersion = 1,
            CreatedAt = DateTime.UtcNow
        };

        db.Companies.Add(company);
        db.People.Add(person);
        db.Roles.Add(role);
        db.Employees.Add(employee);
        db.Accounts.Add(account);
        db.AccountCredentials.Add(credential);
        db.AccountTokens.Add(token);
        await db.SaveChangesAsync();

        #endregion

        var auth = new AuthService(db, BuildJwtService());

        var beforeLogin = DateTime.UtcNow;
        var result = await auth.Login(new LoginDTO
        {
            Email = "ana@kai.cr",
            Password = "Secreta123"
        });

        //Validacion de null
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));

        // Validacion de datos
        Assert.Equal("Ana Lopez", result.UserName);
        Assert.Equal("RRHH", result.RoleName);
        Assert.Equal("ana@kai.cr", result.UserEmail);

        var minExpectedExpiration = beforeLogin.AddSeconds(3500);
        Assert.True(result.AccessTokenExpiration >= minExpectedExpiration);
    }

    [Fact]
    public async Task Login_WithInvalidPassword()
    {
        await using var db = BuildContext();

        //Password correcta: Secreta123
        #region Add Neccesary Data

        var company = new Company { Uuid = Guid.NewGuid(), Name = "KAI", LegalId = "3101111111", CountryCode = "CR", Status = "ACTIVE", CreatedAt = DateTime.UtcNow };
        var person = new Person { Uuid = Guid.NewGuid(), NationalId = "123456789", FirstName = "Ana", LastName = "Lopez", Email = "ana2@kai.cr", CreatedAt = DateTime.UtcNow };
        var role = new Role { Uuid = Guid.NewGuid(), Name = "RRHH", Level = 2, Status = "ACTIVE", CreatedAt = DateTime.UtcNow };
        var employee = new Employee { Uuid = Guid.NewGuid(), CompanyUuid = company.Uuid, PersonUuid = person.Uuid, HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-20)), Status = "ACTIVE", CreatedAt = DateTime.UtcNow };
        var account = new Account { Uuid = Guid.NewGuid(), CompanyUuid = company.Uuid, PersonUuid = person.Uuid, EmployeeUuid = employee.Uuid, RoleUuid = role.Uuid, Status = "ACTIVE", CreatedAt = DateTime.UtcNow, PersonUu = person, RoleUu = role };
        var (hashed, salt) = Encript.EncriptPassword("Secreta123");
        var credential = new AccountCredential { Uuid = Guid.NewGuid(), AccountUuid = account.Uuid, Password = hashed, Salt = salt, CreatedAt = DateTime.UtcNow };
        var token = new AccountToken { Uuid = Guid.NewGuid(), AccountUuid = account.Uuid, RefreshToken = "seed-refresh-token", RefreshTokenExpiration = DateTime.UtcNow.AddDays(1), TokenVersion = 1, CreatedAt = DateTime.UtcNow };

        db.Companies.Add(company);
        db.People.Add(person);
        db.Roles.Add(role);
        db.Employees.Add(employee);
        db.Accounts.Add(account);
        db.AccountCredentials.Add(credential);
        db.AccountTokens.Add(token);
        await db.SaveChangesAsync();

        #endregion

        var auth = new AuthService(db, BuildJwtService());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => auth.Login(new LoginDTO
        {
            Email = "ana2@kai.cr",
            Password = "Abcd12345!"
        }));
    }

    [Fact]
    public async Task Login_WithInactiveAccount_ShouldThrowUnauthorized()
    {
        await using var db = BuildContext();

        var company = new Company { Uuid = Guid.NewGuid(), Name = "KAI", LegalId = "3101111111", CountryCode = "CR", Status = "ACTIVE", CreatedAt = DateTime.UtcNow };
        var person = new Person { Uuid = Guid.NewGuid(), NationalId = "123456789", FirstName = "Luis", LastName = "Perez", Email = "luis@kai.cr", CreatedAt = DateTime.UtcNow };
        var role = new Role { Uuid = Guid.NewGuid(), Name = "RRHH", Level = 2, Status = "ACTIVE", CreatedAt = DateTime.UtcNow };
        var employee = new Employee { Uuid = Guid.NewGuid(), CompanyUuid = company.Uuid, PersonUuid = person.Uuid, HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-20)), Status = "ACTIVE", CreatedAt = DateTime.UtcNow };
        var account = new Account { Uuid = Guid.NewGuid(), CompanyUuid = company.Uuid, PersonUuid = person.Uuid, EmployeeUuid = employee.Uuid, RoleUuid = role.Uuid, Status = "INACTIVE", CreatedAt = DateTime.UtcNow, PersonUu = person, RoleUu = role };
        var (hashed, salt) = Encript.EncriptPassword("Secreta123");
        var credential = new AccountCredential { Uuid = Guid.NewGuid(), AccountUuid = account.Uuid, Password = hashed, Salt = salt, CreatedAt = DateTime.UtcNow };
        var token = new AccountToken { Uuid = Guid.NewGuid(), AccountUuid = account.Uuid, RefreshToken = "seed-refresh-token", RefreshTokenExpiration = DateTime.UtcNow.AddDays(1), TokenVersion = 1, CreatedAt = DateTime.UtcNow };

        db.Companies.Add(company);
        db.People.Add(person);
        db.Roles.Add(role);
        db.Employees.Add(employee);
        db.Accounts.Add(account);
        db.AccountCredentials.Add(credential);
        db.AccountTokens.Add(token);
        await db.SaveChangesAsync();

        var auth = new AuthService(db, BuildJwtService());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => auth.Login(new LoginDTO
        {
            Email = "luis@kai.cr",
            Password = "Secreta123"
        }));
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

    private static JwtService BuildJwtService()
    {
        var values = new Dictionary<string, string?>
        {
            ["Jwt:SecretKey"] = "ClaveSuperSeguraParaTests1234567890",
            ["Jwt:Issuer"] = "tests",
            ["Jwt:Audience"] = "tests",
            ["Jwt:AccessTokenDurationInSeconds"] = "3600"
        };

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        return new JwtService(config);
    }
}
