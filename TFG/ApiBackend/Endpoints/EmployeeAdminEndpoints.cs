using Aplicacion.DTOs.Employee;
using Aplicacion.DTOs.User;
using Aplicacion.UseCases;
using Dominio.Enums;
using Infrastructura.Contexto;
using Infrastructura.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ApiBackend.Endpoints;

public static class EmployeeAdminEndpoints
{
    public static void MapEmployeeAdminEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/employee-admin")
            .WithTags("EmployeeAdmin")
            .RequireAuthorization();

        group.MapGet("/active-summary", async (TFGContext db, ClaimsPrincipal principal) =>
        {
            var companyUuid = principal.GetAccountCompany();

            var data = await db.Employees
                .AsNoTracking()
                .Include(e => e.PersonUu)
                .Where(e =>
                    e.DeletedAt == null &&
                    e.Status == EntitiesStatus.Active &&
                    e.CompanyUuid == companyUuid &&
                    !db.Terminations.Any(t => t.EmployeeUuid == e.Uuid))  // Excluir empleados liquidados
                .OrderBy(e => e.PersonUu.LastName)
                .ThenBy(e => e.PersonUu.FirstName)
                .Select(e => new
                {
                    e.Uuid,
                    FullName = e.PersonUu.FirstName + " " + e.PersonUu.LastName,
                    e.CompanyUuid,
                    e.DepartmentUuid,
                    e.Status
                })
                .ToListAsync();

            return Results.Ok(data);
        })
        .WithName("GetActiveEmployeeSummary");

        group.MapGet("/{employeeUuid:guid}", async (Guid employeeUuid, ClaimsPrincipal principal, TFGContext db) =>
        {
            var companyUuid = principal.GetAccountCompany();

            var employee = await db.Employees
                .AsNoTracking()
                .Include(e => e.PersonUu)
                .Where(e => e.Uuid == employeeUuid && e.DeletedAt == null && e.CompanyUuid == companyUuid)
                .Select(e => new
                {
                    e.Uuid,
                    e.DepartmentUuid,
                    e.JobPositionUuid,
                    e.HireDate,
                    e.Status,
                    PersonUuid = e.PersonUu!.Uuid,
                    e.PersonUu.FirstName,
                    e.PersonUu.LastName,
                    e.PersonUu.NationalId,
                    e.PersonUu.Email,
                    Phone = e.PersonUu.Phone,
                    e.PersonUu.DateOfBirth,
                    e.PersonUu.Address,
                    e.PersonUu.DistrictUuid,
                    e.PersonUu.ValidChildrenCount,
                    e.PersonUu.SpouseCredit,
                    RoleUuid = db.Accounts
                        .Where(a => a.EmployeeUuid == e.Uuid && a.DeletedAt == null)
                        .Select(a => (Guid?)a.RoleUuid)
                        .FirstOrDefault(),
                    Contract = db.EmploymentContracts
                        .Where(c => c.EmployeeUuid == e.Uuid && c.DeletedAt == null && c.Status == EntitiesStatus.Active)
                        .OrderByDescending(c => c.StartDate)
                        .Select(c => new
                        {
                            c.StartDate,
                            c.BaseSalary,
                            c.SalaryType,
                            c.PayFrequency,
                            c.Currency,
                            c.WorkScheduleUuid
                        })
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync();

            return employee is null ? Results.NotFound() : Results.Ok(employee);
        })
        .WithName("GetEmployeeAdminDetail");

        group.MapPost("/", async (
            CreateEmployeeAdminRequest request,
            ClaimsPrincipal principal,
            TFGContext db,
            PersonUseCase personUseCase,
            EmployeeUseCase employeeUseCase,
            AccountUseCase accountUseCase,
            EmploymentContractUseCase employmentContractUseCase) =>
        {
            var validationError = await ValidateCreateOrUpdateRequest(request, db, null);
            if (validationError is not null)
                return Results.BadRequest(validationError);

            var companyUuid = principal.GetAccountCompany();
            var today = DateOnly.FromDateTime(DateTime.Now);
            var hireDate = request.HireDate ?? request.ContractStartDate ?? today;
            var contractStart = request.ContractStartDate ?? hireDate;

            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                var person = await personUseCase.CreatePerson(new UpsertPersonDTO
                {
                    FirstName = request.FirstName.Trim(),
                    LastName = request.LastName.Trim(),
                    NationalId = request.NationalId.Trim(),
                    Email = request.Email.Trim().ToLowerInvariant(),
                    Phone = request.Phone?.Trim(),
                    DateOfBirth = request.DateOfBirth!.Value,
                    Address = request.Address?.Trim(),
                    DistrictUuid = request.DistrictUuid,
                    ValidChildrenCount = request.ValidChildrenCount,
                    SpouseCredit = request.SpouseCredit
                });

                var employee = await employeeUseCase.CreateEmployee(new UpsertEmployeeDTO
                {
                    CompanyUuid = companyUuid,
                    PersonUuid = person.Uuid,
                    DepartmentUuid = request.DepartmentUuid,
                    JobPositionUuid = request.JobPositionUuid,
                    HireDate = hireDate,
                    Status = EntitiesStatus.Active
                });

                await employmentContractUseCase.Create(new UpsertEmploymentContractDTO
                {
                    EmployeeUuid = employee.Uuid,
                    StartDate = contractStart,
                    EndDate = null,
                    SalaryType = request.SalaryType.Trim().ToUpperInvariant(),
                    BaseSalary = request.BaseSalary,
                    PayFrequency = request.PayFrequency.Trim().ToUpperInvariant(),
                    Currency = request.Currency.Trim().ToUpperInvariant(),
                    WorkScheduleUuid = request.WorkScheduleUuid!.Value
                });

                await accountUseCase.CreateAccount(new CreateAccountDTO
                {
                    CompanyUuid = companyUuid,
                    PersonUuid = person.Uuid,
                    EmployeeUuid = employee.Uuid,
                    RoleUuid = request.RoleUuid!.Value,
                    Password = request.Password,
                    Status = EntitiesStatus.Active
                });

                await tx.CommitAsync();

                return Results.Created($"/api/employee-admin/{employee.Uuid}", new
                {
                    employee.Uuid,
                    FullName = person.FirstName + " " + person.LastName,
                    employee.CompanyUuid,
                    employee.DepartmentUuid,
                    employee.Status
                });
            }
            catch
            {
                await tx.RollbackAsync();
                return Results.BadRequest("error, intentalo mas tarde");
            }
        })
        .WithName("CreateEmployeeAdmin");

        group.MapPut("/{employeeUuid:guid}", async (
            Guid employeeUuid,
            UpdateEmployeeAdminRequest request,
            ClaimsPrincipal principal,
            TFGContext db,
            PersonUseCase personUseCase,
            EmployeeUseCase employeeUseCase,
            EmploymentContractUseCase employmentContractUseCase) =>
        {
            var companyUuid = principal.GetAccountCompany();

            var current = await db.Employees
                .AsNoTracking()
                .Where(e => e.Uuid == employeeUuid && e.DeletedAt == null && e.CompanyUuid == companyUuid)
                .Select(e => new { e.Uuid, e.PersonUuid })
                .FirstOrDefaultAsync();

            if (current is null)
                return Results.NotFound();

            var validationError = await ValidateCreateOrUpdateRequest(new CreateEmployeeAdminRequest
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                NationalId = request.NationalId,
                Email = request.Email,
                Phone = request.Phone,
                DepartmentUuid = request.DepartmentUuid,
                JobPositionUuid = request.JobPositionUuid,
                RoleUuid = request.RoleUuid,
                Password = "",
                DateOfBirth = request.DateOfBirth,
                Address = request.Address,
                DistrictUuid = request.DistrictUuid,
                ValidChildrenCount = request.ValidChildrenCount,
                SpouseCredit = request.SpouseCredit,
                HireDate = request.HireDate,
                ContractStartDate = request.ContractStartDate,
                BaseSalary = request.BaseSalary,
                SalaryType = request.SalaryType,
                PayFrequency = request.PayFrequency,
                Currency = request.Currency,
                WorkScheduleUuid = request.WorkScheduleUuid
            }, db, current.PersonUuid);

            if (validationError is not null)
                return Results.BadRequest(validationError);

            var hireDate = request.HireDate ?? DateOnly.FromDateTime(DateTime.Now);
            var contractStart = request.ContractStartDate ?? hireDate;

            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                await personUseCase.UpdatePerson(current.PersonUuid, new UpsertPersonDTO
                {
                    FirstName = request.FirstName.Trim(),
                    LastName = request.LastName.Trim(),
                    NationalId = request.NationalId.Trim(),
                    Email = request.Email.Trim().ToLowerInvariant(),
                    Phone = request.Phone?.Trim(),
                    DateOfBirth = request.DateOfBirth!.Value,
                    Address = request.Address?.Trim(),
                    DistrictUuid = request.DistrictUuid,
                    ValidChildrenCount = request.ValidChildrenCount,
                    SpouseCredit = request.SpouseCredit
                });

                await employeeUseCase.UpdateEmployee(employeeUuid, new UpsertEmployeeDTO
                {
                    CompanyUuid = companyUuid,
                    PersonUuid = current.PersonUuid,
                    DepartmentUuid = request.DepartmentUuid,
                    JobPositionUuid = request.JobPositionUuid,
                    HireDate = hireDate,
                    Status = EntitiesStatus.Active
                });

                if (request.RoleUuid.HasValue && request.RoleUuid.Value != Guid.Empty)
                {
                    await db.Accounts
                        .Where(a => a.EmployeeUuid == employeeUuid && a.DeletedAt == null)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(a => a.RoleUuid, request.RoleUuid.Value)
                            .SetProperty(a => a.UpdatedAt, DateTime.UtcNow));
                }

                var activeContract = await employmentContractUseCase.GetActive(employeeUuid);
                var contractDto = new UpsertEmploymentContractDTO
                {
                    EmployeeUuid = employeeUuid,
                    StartDate = contractStart,
                    EndDate = null,
                    SalaryType = request.SalaryType.Trim().ToUpperInvariant(),
                    BaseSalary = request.BaseSalary,
                    PayFrequency = request.PayFrequency.Trim().ToUpperInvariant(),
                    Currency = request.Currency.Trim().ToUpperInvariant(),
                    WorkScheduleUuid = request.WorkScheduleUuid!.Value
                };

                if (activeContract is null)
                    await employmentContractUseCase.Create(contractDto);
                else
                    await employmentContractUseCase.Update(activeContract.Uuid, contractDto);

                await tx.CommitAsync();
                return Results.Ok();
            }
            catch
            {
                await tx.RollbackAsync();
                return Results.BadRequest("error, intentalo mas tarde");
            }
        })
        .WithName("UpdateEmployeeAdmin");
    }

    private static async Task<string?> ValidateCreateOrUpdateRequest(CreateEmployeeAdminRequest request, TFGContext db, Guid? currentPersonUuid)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName) ||
            string.IsNullOrWhiteSpace(request.LastName) ||
            string.IsNullOrWhiteSpace(request.NationalId) ||
            string.IsNullOrWhiteSpace(request.Email))
        {
            return "Nombre, apellido, cédula y correo son obligatorios.";
        }

        if (!request.DateOfBirth.HasValue)
            return "La fecha de nacimiento es obligatoria.";

        if (request.DateOfBirth.Value > DateOnly.FromDateTime(DateTime.Today.AddYears(-18)))
            return "El empleado debe ser mayor de 18 años.";

        if (!request.DepartmentUuid.HasValue || request.DepartmentUuid == Guid.Empty)
            return "Departamento es obligatorio.";

        if (!request.RoleUuid.HasValue || request.RoleUuid == Guid.Empty)
            return "Rol es obligatorio para crear acceso al sistema.";

        if (currentPersonUuid is null && (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8))
            return "La contraseña es obligatoria y debe tener al menos 8 caracteres.";

        if (!request.WorkScheduleUuid.HasValue || request.WorkScheduleUuid == Guid.Empty)
            return "Debe seleccionar un horario de trabajo.";

        if (!string.IsNullOrWhiteSpace(request.Phone) && !request.Phone.All(char.IsDigit))
            return "El teléfono solo puede contener números.";

        if (!string.IsNullOrWhiteSpace(request.Phone) && request.Phone.Length > 0 && "0139".Contains(request.Phone[0]))
            return "El número de teléfono no puede iniciar con 0, 1, 3 o 9.";

        if (currentPersonUuid is null && request.HireDate.HasValue && request.HireDate.Value <= DateOnly.FromDateTime(DateTime.Today))
            return "La fecha de ingreso debe ser una fecha futura.";

        if (request.BaseSalary <= 0)
            return "El salario base debe ser mayor a 0.";

        if (string.IsNullOrWhiteSpace(request.SalaryType) ||
            string.IsNullOrWhiteSpace(request.PayFrequency) ||
            string.IsNullOrWhiteSpace(request.Currency))
        {
            return "Los datos del contrato son obligatorios.";
        }

        if (!string.Equals(request.Currency.Trim(), "CRC", StringComparison.OrdinalIgnoreCase))
            return "La única moneda permitida es CRC.";

        var normalizedNationalId = request.NationalId.Trim();
        var nationalIdExists = await db.People
            .AsNoTracking()
            .AnyAsync(p => p.DeletedAt == null && p.NationalId == normalizedNationalId && (!currentPersonUuid.HasValue || p.Uuid != currentPersonUuid.Value));

        if (nationalIdExists)
            return "La cédula ya está registrada por otra persona.";

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var emailExists = await db.People
            .AsNoTracking()
            .AnyAsync(p => p.DeletedAt == null && p.Email.ToLower() == normalizedEmail && (!currentPersonUuid.HasValue || p.Uuid != currentPersonUuid.Value));

        if (emailExists)
            return "El correo ya está registrado por otra persona.";

        return null;
    }

    public sealed class CreateEmployeeAdminRequest
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string NationalId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public DateOnly? DateOfBirth { get; set; }
        public string? Address { get; set; }
        public Guid? DistrictUuid { get; set; }
        public int? ValidChildrenCount { get; set; }
        public bool? SpouseCredit { get; set; }
        public Guid? DepartmentUuid { get; set; }
        public Guid? JobPositionUuid { get; set; }
        public Guid? RoleUuid { get; set; }
        public string Password { get; set; } = string.Empty;
        public DateOnly? HireDate { get; set; }
        public DateOnly? ContractStartDate { get; set; }
        public decimal BaseSalary { get; set; }
        public string SalaryType { get; set; } = string.Empty;
        public string PayFrequency { get; set; } = string.Empty;
        public string Currency { get; set; } = "CRC";
        public Guid? WorkScheduleUuid { get; set; }
    }

    public sealed class UpdateEmployeeAdminRequest
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string NationalId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public DateOnly? DateOfBirth { get; set; }
        public string? Address { get; set; }
        public Guid? DistrictUuid { get; set; }
        public int? ValidChildrenCount { get; set; }
        public bool? SpouseCredit { get; set; }
        public Guid? DepartmentUuid { get; set; }
        public Guid? JobPositionUuid { get; set; }
        public Guid? RoleUuid { get; set; }
        public DateOnly? HireDate { get; set; }
        public DateOnly? ContractStartDate { get; set; }
        public decimal BaseSalary { get; set; }
        public string SalaryType { get; set; } = string.Empty;
        public string PayFrequency { get; set; } = string.Empty;
        public string Currency { get; set; } = "CRC";
        public Guid? WorkScheduleUuid { get; set; }
    }
}
