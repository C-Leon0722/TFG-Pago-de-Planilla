using Aplicacion.DTOs.Employee.LeaveRequested;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using FluentAssertions;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Aplicacion.Tests;

public class LeaveRequestIncapacityTests
{
    [Fact]
    public async Task RequestIncapacity_WithoutAttachments_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new LeaveRequestUseCase(db);

        var dto = new CreateLeaveRequestIncapacityDTO
        {
            LeaveTypeUuid = Guid.NewGuid(),
            StartDate = DateTime.Today.AddDays(-1),
            EndDate = DateTime.Today.AddDays(-1),
            Reason = "Enfermedad",
            Attachments = new List<CreateLeaveAttachmentDTO>()
        };

        var act = () => useCase.RequestIncapacity(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*adjunto*");
    }

    [Fact]
    public async Task RequestIncapacity_EndDateBeforeStart_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new LeaveRequestUseCase(db);

        var dto = new CreateLeaveRequestIncapacityDTO
        {
            LeaveTypeUuid = Guid.NewGuid(),
            StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddDays(-2),
            Reason = "Enfermedad",
            Attachments = new List<CreateLeaveAttachmentDTO>
            {
                new() { FileName = "doc.pdf", ContentType = "application/pdf", ContentBase64 = Convert.ToBase64String(new byte[] { 1, 2, 3 }) }
            }
        };

        var act = () => useCase.RequestIncapacity(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task RequestIncapacity_FutureStartDate_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new LeaveRequestUseCase(db);

        var dto = new CreateLeaveRequestIncapacityDTO
        {
            LeaveTypeUuid = Guid.NewGuid(),
            StartDate = DateTime.Today.AddDays(1),
            EndDate = DateTime.Today.AddDays(2),
            Reason = "Enfermedad",
            Attachments = new List<CreateLeaveAttachmentDTO>
            {
                new() { FileName = "doc.pdf", ContentType = "application/pdf", ContentBase64 = Convert.ToBase64String(new byte[] { 1, 2, 3 }) }
            }
        };

        var act = () => useCase.RequestIncapacity(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*anteriores*");
    }

    [Fact]
    public async Task RequestIncapacity_MoreThan30DaysAgo_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new LeaveRequestUseCase(db);

        var dto = new CreateLeaveRequestIncapacityDTO
        {
            LeaveTypeUuid = Guid.NewGuid(),
            StartDate = DateTime.Today.AddDays(-35),
            EndDate = DateTime.Today.AddDays(-31),
            Reason = "Enfermedad",
            Attachments = new List<CreateLeaveAttachmentDTO>
            {
                new() { FileName = "doc.pdf", ContentType = "application/pdf", ContentBase64 = Convert.ToBase64String(new byte[] { 1, 2, 3 }) }
            }
        };

        var act = () => useCase.RequestIncapacity(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*30 días*");
    }

    [Fact]
    public async Task RequestIncapacity_DuplicateDates_ShouldThrow()
    {
        await using var db = BuildContext();

        var employeeUuid = Guid.NewGuid();

        db.Employees.Add(new Employee
        {
            Uuid = employeeUuid,
            CompanyUuid = Guid.NewGuid(),
            PersonUuid = Guid.NewGuid(),
            HireDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)),
            Status = EntitiesStatus.Active,
            CreatedAt = DateTime.UtcNow
        });

        var leaveTypeUuid = Guid.NewGuid();
        db.LeaveTypes.Add(new LeaveType
        {
            Uuid = leaveTypeUuid,
            Code = "INC",
            Name = "Incapacidad",
            CountsAsWork = false,
            PaidPolicy = "UNPAID",
            CreatedAt = DateTime.UtcNow
        });

        var yesterday = DateTime.Today.AddDays(-1);
        db.LeaveRequests.Add(new LeaveRequest
        {
            Uuid = Guid.NewGuid(),
            EmployeeUuid = employeeUuid,
            LeaveTypeUuid = leaveTypeUuid,
            StartDate = yesterday,
            EndDate = yesterday,
            TotalDays = 1,
            Reason = "Original",
            Status = EntitiesStatus.Pending,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        var useCase = new LeaveRequestUseCase(db);

        var dto = new CreateLeaveRequestIncapacityDTO
        {
            LeaveTypeUuid = leaveTypeUuid,
            StartDate = yesterday,
            EndDate = yesterday,
            Reason = "Duplicado",
            Attachments = new List<CreateLeaveAttachmentDTO>
            {
                new() { FileName = "doc.pdf", ContentType = "application/pdf", ContentBase64 = Convert.ToBase64String(new byte[] { 1, 2, 3 }) }
            }
        };

        var act = () => useCase.RequestIncapacity(employeeUuid, dto);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*ya existe*");
    }

    [Fact]
    public async Task RequestVacations_PastStartDate_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new LeaveRequestUseCase(db);

        var dto = new CreateLeaveRequestDTO
        {
            LeaveTypeUuid = Guid.NewGuid(),
            StartDate = DateTime.Today.AddDays(-1),
            EndDate = DateTime.Today,
            Reason = "Vacaciones"
        };

        var act = () => useCase.RequestVacations(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*a partir de hoy*");
    }

    [Fact]
    public async Task RequestVacations_EndBeforeStart_ShouldThrow()
    {
        await using var db = BuildContext();
        var useCase = new LeaveRequestUseCase(db);

        var dto = new CreateLeaveRequestDTO
        {
            LeaveTypeUuid = Guid.NewGuid(),
            StartDate = DateTime.Today.AddDays(5),
            EndDate = DateTime.Today.AddDays(2),
            Reason = "Vacaciones"
        };

        var act = () => useCase.RequestVacations(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    private static TFGContext BuildContext()
    {
        var options = new DbContextOptionsBuilder<TFGContext>()
            .UseInMemoryDatabase($"leave-incapacity-tests-{Guid.NewGuid()}")
            .Options;

        return new TFGContext(options);
    }
}
