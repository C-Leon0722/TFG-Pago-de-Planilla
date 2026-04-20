using Aplicacion.Options;
using Aplicacion.Services;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using FluentAssertions;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace Aplicacion.Tests;

public class OvertimeUseCaseTests
{
    #region Validation - Hours

    [Theory]
    [InlineData(0.5)]  // menor que 1
    [InlineData(4.5)]  // mayor que 4
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.3)]  // no es múltiplo de 0.5
    public async Task RequestOvertime_InvalidHours_ShouldThrow(decimal hours)
    {
        await using var db = BuildContext();
        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());

        var act = () => useCase.RequestOvertime(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), hours, OvertimeRateType.Extra15);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    [InlineData(2.5)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task RequestOvertime_ValidHours_ShouldNotThrowForHoursValidation(decimal hours)
    {
        // Estas horas son válidas en formato, pero fallarán por otras validaciones (empleado no encontrado).
        await using var db = BuildContext();
        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());

        var act = () => useCase.RequestOvertime(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), hours, OvertimeRateType.Extra15);

        // Debe fallar por "empleado no encontrado", no por validación de horas
        var ex = await act.Should().ThrowAsync<ArgumentException>();
        ex.Which.Message.Should().NotContain("horas extra deben ser");
    }

    #endregion

    #region Validation - Rate Type

    [Fact]
    public async Task RequestOvertime_InvalidRateType_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());

        var act = () => useCase.RequestOvertime(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), 1m, "INVALID_TYPE");

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*tarifa*");
    }

    #endregion

    #region Validation - Date Range

    [Fact]
    public async Task RequestOvertime_FutureDate_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());

        var futureDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        var act = () => useCase.RequestOvertime(Guid.NewGuid(), futureDate, 1m, OvertimeRateType.Extra15);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*semana*");
    }

    [Fact]
    public async Task RequestOvertime_DateOlderThanOneWeek_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());

        var oldDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-8));

        var act = () => useCase.RequestOvertime(Guid.NewGuid(), oldDate, 1m, OvertimeRateType.Extra15);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*semana*");
    }

    #endregion

    #region Approval / Rejection

    [Fact]
    public async Task Approve_InvalidHours_ShouldReturnFalse()
    {
        await using var db = BuildContext();
        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());

        var result = await useCase.Approve(Guid.NewGuid(), 0);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task Approve_ExceedMaxHours_ShouldReturnFalse()
    {
        await using var db = BuildContext();
        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());

        var result = await useCase.Approve(Guid.NewGuid(), 5);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task Approve_NonexistentRequest_ShouldReturnFalse()
    {
        await using var db = BuildContext();
        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());

        var result = await useCase.Approve(Guid.NewGuid(), 2);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task Reject_PendingRequest_ShouldSetRejectedStatus()
    {
        await using var db = BuildContext();

        var request = new OvertimeRequest
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = Guid.NewGuid(),
            RequestDate = DateOnly.FromDateTime(DateTime.Today),
            HoursRequested = 2m,
            Status = EntitiesStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        db.OvertimeRequests.Add(request);
        await db.SaveChangesAsync();

        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());
        var result = await useCase.Reject(request.Uuid);

        result.Should().BeTrue();

        var updated = await db.OvertimeRequests.FirstAsync(o => o.Uuid == request.Uuid);
        updated.Status.Should().Be(EntitiesStatus.Rejected);
    }

    [Fact]
    public async Task Reject_AlreadyApprovedRequest_ShouldReturnFalse()
    {
        await using var db = BuildContext();

        var request = new OvertimeRequest
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = Guid.NewGuid(),
            RequestDate = DateOnly.FromDateTime(DateTime.Today),
            HoursRequested = 2m,
            Status = EntitiesStatus.Approved,
            CreatedAt = DateTime.UtcNow
        };

        db.OvertimeRequests.Add(request);
        await db.SaveChangesAsync();

        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());
        var result = await useCase.Reject(request.Uuid);

        result.Should().BeFalse();
    }

    #endregion

    #region Cancel

    [Fact]
    public async Task CancelPending_ByOwner_ShouldSoftDelete()
    {
        await using var db = BuildContext();

        var employeeUuid = Guid.NewGuid();
        var request = new OvertimeRequest
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = employeeUuid,
            RequestDate = DateOnly.FromDateTime(DateTime.Today),
            HoursRequested = 1.5m,
            Status = EntitiesStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        db.OvertimeRequests.Add(request);
        await db.SaveChangesAsync();

        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());
        var result = await useCase.CancelPending(request.Uuid, employeeUuid);

        result.Should().BeTrue();

        var updated = await db.OvertimeRequests.FirstAsync(o => o.Uuid == request.Uuid);
        updated.DeletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task CancelPending_ByDifferentEmployee_ShouldReturnFalse()
    {
        await using var db = BuildContext();

        var request = new OvertimeRequest
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = Guid.NewGuid(),
            RequestDate = DateOnly.FromDateTime(DateTime.Today),
            HoursRequested = 1.5m,
            Status = EntitiesStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        db.OvertimeRequests.Add(request);
        await db.SaveChangesAsync();

        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());
        var result = await useCase.CancelPending(request.Uuid, Guid.NewGuid());

        result.Should().BeFalse();
    }

    #endregion

    #region Duplicate Request

    [Fact]
    public async Task RequestOvertime_DuplicateSameDay_ShouldThrow()
    {
        await using var db = BuildContext();

        var employeeUuid = Guid.NewGuid();
        var workDate = DateOnly.FromDateTime(DateTime.Today);

        var employee = new Employee
        {
            Uuid = employeeUuid,
            CompanyUuid = Guid.NewGuid(),
            PersonUuid = Guid.NewGuid(),
            HireDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)),
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        var attendance = new Attendance
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = employeeUuid,
            WorkDate = workDate,
            CheckIn = DateTime.UtcNow.AddHours(-10),
            CheckOut = DateTime.UtcNow.AddHours(-1),
            HoursWorked = 9m,
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        var existingRequest = new OvertimeRequest
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = employeeUuid,
            RequestDate = workDate,
            HoursRequested = 1m,
            Status = EntitiesStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        var schedule = new WorkSchedule
        {
            Uuid = Guid.NewGuid(),
            Name = "Regular",
            WeeklyHours = 48,
            DayStart = new TimeOnly(8, 0),
            DayEnd = new TimeOnly(17, 0),
            DaysOfWeek = "1,2,3,4,5",
            CreatedAt = DateTime.UtcNow
        };

        var contract = new EmploymentContract
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = employeeUuid,
            StartDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)),
            BaseSalary = 500_000m,
            SalaryType = "MONTHLY",
            PayFrequency = "BIWEEKLY",
            Currency = "CRC",
            WorkScheduleUuid = schedule.Uuid,
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        db.Employees.Add(employee);
        db.Attendances.Add(attendance);
        db.OvertimeRequests.Add(existingRequest);
        db.WorkSchedules.Add(schedule);
        db.EmploymentContracts.Add(contract);
        await db.SaveChangesAsync();

        var useCase = new OvertimeUseCase(db, MockRuntimeSettings());

        var act = () => useCase.RequestOvertime(employeeUuid, workDate, 1m, OvertimeRateType.Extra15);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    #endregion

    private static IPayrollRuntimeSettingsService MockRuntimeSettings()
    {
        var mock = new Mock<IPayrollRuntimeSettingsService>();
        mock.Setup(m => m.GetAsync()).ReturnsAsync(new PayrollCROptions());
        return mock.Object;
    }

    private static TFGContext BuildContext()
    {
        var options = new DbContextOptionsBuilder<TFGContext>()
            .UseInMemoryDatabase($"overtime-tests-{Guid.NewGuid()}")
            .Options;

        return new TFGContext(options);
    }
}
