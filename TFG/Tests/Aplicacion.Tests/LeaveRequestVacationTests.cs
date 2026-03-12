using Aplicacion.DTOs.Employee.LeaveRequested;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Aplicacion.Tests;

public class LeaveRequestVacationTests
{
    [Fact]
    public async Task RequestVacations_WithAvailableDays_ShouldCreatePendingRequest()
    {
        // Arrange: colaborador activo con más de 1 año de antigüedad (debe tener días disponibles).
        await using var db = BuildContext();

        var employee = new Employee
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = Guid.NewGuid(),
            PersonUuid = Guid.NewGuid(),
            HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-2)),
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        var vacationType = new LeaveType
        {
            Uuid = Guid.NewGuid(),
            Code = "VAC",
            Name = "Vacaciones",
            CountsAsWork = false,
            PaidPolicy = "PAID",
            CreatedAt = DateTime.UtcNow
        };

        db.Employees.Add(employee);
        db.LeaveTypes.Add(vacationType);
        await db.SaveChangesAsync();

        var useCase = new LeaveRequestUseCase(db);

        var start = DateTime.Today.AddDays(1);
        var end = DateTime.Today.AddDays(2); // 2 días solicitados

        var dto = new CreateLeaveRequestDTO
        {
            LeaveTypeUuid = vacationType.Uuid,
            StartDate = start,
            EndDate = end,
            Reason = "Vacaciones familiares"
        };

        // Act
        var created = await useCase.RequestVacations(employee.Uuid, dto);

        // Assert: solicitud creada en estado pendiente.
        Assert.True(created);

        var savedRequest = await db.LeaveRequests
            .SingleOrDefaultAsync(x => x.EmployeeUuid == employee.Uuid && x.LeaveTypeUuid == vacationType.Uuid);

        Assert.NotNull(savedRequest);
        Assert.Equal(EntitiesStatus.Pending, savedRequest!.Status);
        Assert.Equal(2m, savedRequest.TotalDays);
    }

    [Fact]
    public async Task RequestVacations_WithoutAvailableDays_ShouldThrowArgumentException()
    {
        // Arrange: colaborador recién ingresado (días disponibles ~ 0) solicitando más días de los que tiene.
        await using var db = BuildContext();

        var employee = new Employee
        {
            Uuid = Guid.NewGuid(),
            CompanyUuid = Guid.NewGuid(),
            PersonUuid = Guid.NewGuid(),
            HireDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        var vacationType = new LeaveType
        {
            Uuid = Guid.NewGuid(),
            Code = "VAC",
            Name = "Vacaciones",
            CountsAsWork = false,
            PaidPolicy = "PAID",
            CreatedAt = DateTime.UtcNow
        };

        db.Employees.Add(employee);
        db.LeaveTypes.Add(vacationType);
        await db.SaveChangesAsync();

        var useCase = new LeaveRequestUseCase(db);

        var dto = new CreateLeaveRequestDTO
        {
            LeaveTypeUuid = vacationType.Uuid,
            StartDate = DateTime.Today.AddDays(1),
            EndDate = DateTime.Today.AddDays(5), // 5 días
            Reason = "Vacaciones"
        };

        // Act + Assert: debe fallar por insuficiencia de días disponibles.
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => useCase.RequestVacations(employee.Uuid, dto));
        Assert.Contains("No tienes suficientes días de vacaciones disponibles", ex.Message);
    }

    private static TFGContext BuildContext()
    {
        var options = new DbContextOptionsBuilder<TFGContext>()
            .UseInMemoryDatabase($"leave-vacation-tests-{Guid.NewGuid()}")
            .Options;

        return new TFGContext(options);
    }
}
