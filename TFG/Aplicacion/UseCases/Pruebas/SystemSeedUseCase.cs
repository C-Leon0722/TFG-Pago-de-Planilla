using Aplicacion.DTOs;
using Aplicacion.DTOs.Companies;
using Aplicacion.DTOs.User;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.Pruebas
{
    public class SystemSeedUseCase
    {
        private readonly TFGContext _db;
        private readonly LeaveTypeUseCase _leaveType;
        private readonly EarningTypeUseCase _earningType;
        private readonly DeductionTypeUseCase _deductionType;
        private readonly RoleUseCase _role;
        private readonly WorkScheduleUseCase _workSchedule;
        private readonly CompanyUseCase _company;
        private readonly PersonUseCase _person;
        private readonly EmployeeUseCase _employee;
        private readonly AccountUseCase _account;
        private readonly LocationSeedUseCase _locationSeed;

        public SystemSeedUseCase(
            TFGContext db,
            LeaveTypeUseCase leaveType,
            EarningTypeUseCase earningType,
            DeductionTypeUseCase deductionType,
            RoleUseCase role,
            WorkScheduleUseCase workSchedule,
            CompanyUseCase company,
            PersonUseCase person,
            EmployeeUseCase employee,
            AccountUseCase account,
            LocationSeedUseCase locationSeed)
        {
            _db = db;
            _leaveType = leaveType;
            _earningType = earningType;
            _deductionType = deductionType;
            _role = role;
            _workSchedule = workSchedule;
            _company = company;
            _person = person;
            _employee = employee;
            _account = account;
            _locationSeed = locationSeed;
        }

        public async Task SeedAll()
        {
            await SeedRoles();
            await SeedEarningTypes();
            await SeedDeductionTypes();
            await SeedWorkSchedules();
            await SeedLeaveTypes();
            await _locationSeed.SeedLocations();
            await SeedKaiCompanyAndAdmin();
        }

        private async Task SeedRoles()
        {
            await _role.CreateIfNotExists(Guid.Parse("019B6CCB-71F7-7CD3-9FF7-8A77B68682E7"), "Admin", 0);
            await _role.CreateIfNotExists(Guid.Parse("019B6CD2-D134-765F-BE73-0102B05D4686"), "RRHH", 1);
            await _role.CreateIfNotExists(Guid.Parse("019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD"), "Director de Departamento", 2);
            await _role.CreateIfNotExists(Guid.Parse("019B6CD4-8D9B-7909-8343-E435B624624C"), "Colaborador", 3);
        }

        private async Task SeedEarningTypes()
        {
            await _earningType.CreateIfNotExists("BASE", "Salario base");
            await _earningType.CreateIfNotExists("OT", "Horas extra");
            await _earningType.CreateIfNotExists("HOLIDAY", "Trabajo en feriado");
            await _earningType.CreateIfNotExists("BONUS", "Bono manual");
        }

        private async Task SeedDeductionTypes()
        {
            // Empleado (estatutarias)
            await _deductionType.CreateIfNotExists(
                code: "CCSS_SEM",
                name: "CCSS – Seguro Enfermedad y Maternidad",
                scope: "EMPLOYEE");

            await _deductionType.CreateIfNotExists(
                code: "CCSS_IVM",
                name: "CCSS – Invalidez, Vejez y Muerte",
                scope: "EMPLOYEE");

            await _deductionType.CreateIfNotExists(
                code: "BANCO_POPULAR_EMP",
                name: "Banco Popular (Empleado)",
                scope: "EMPLOYEE");

            await _deductionType.CreateIfNotExists(
                code: "CCSS_BPOP_TOTAL",
                name: "CCSS + Banco Popular (Trabajador)",
                scope: "EMPLOYEE");

            await _deductionType.CreateIfNotExists(
                code: "RENTA",
                name: "Impuesto sobre la Renta",
                scope: "EMPLOYEE");

            // Patrono (base para reportes/costos legales)
            await _deductionType.CreateIfNotExists(
                code: "CCSS_SEM_EMPLOYER",
                name: "CCSS SEM (Patrono)",
                scope: "EMPLOYER");

            await _deductionType.CreateIfNotExists(
                code: "CCSS_IVM_EMPLOYER",
                name: "CCSS IVM (Patrono)",
                scope: "EMPLOYER");

            await _deductionType.CreateIfNotExists(
                code: "BANCO_POPULAR_PATRONO",
                name: "Banco Popular (Patrono)",
                scope: "EMPLOYER");
        }

        private async Task SeedWorkSchedules()
        {
            await _workSchedule.CreateIfNotExists(
                "Jornada Diurna",
                48,
                new TimeOnly(8, 0),
                new TimeOnly(17, 0),
                "Horario diurno estándar según Código de Trabajo CR"
            );

            await _workSchedule.CreateIfNotExists(
                "Jornada Nocturna",
                36,
                new TimeOnly(22, 0),
                new TimeOnly(6, 0),
                "Horario nocturno según Código de Trabajo CR"
            );

            await _workSchedule.CreateIfNotExists(
                "Jornada Mixta",
                42,
                new TimeOnly(13, 0),
                new TimeOnly(21, 0),
                "Horario mixto según Código de Trabajo CR"
            );
        }

        private async Task SeedLeaveTypes()
        {
            await _leaveType.CreateIfNotExists("VAC", "Vacaciones", true, "PAID");
            await _leaveType.CreateIfNotExists("INC", "Incapacidad", true, "PAID");
            await _leaveType.CreateIfNotExists("PPAG", "Permiso con goce de salario", true, "PAID");
            await _leaveType.CreateIfNotExists("PNPAG", "Permiso sin goce de salario", false, "UNPAID");

            var suspension = await _db.LeaveTypes
                .FirstOrDefaultAsync(x => x.Code == "SUSP" && x.DeletedAt == null);

            if (suspension is not null)
            {
                suspension.DeletedAt = DateTime.UtcNow;
                suspension.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }
        }

        private async Task SeedKaiCompanyAndAdmin()
        {
            const string kaiLegalId = "KAI-LEGAL-001";
            const string adminEmail = "admin@kaiconstrucciones.cr";
            const string adminPassword = "Admin123!";

            var company = await _db.Companies
                .FirstOrDefaultAsync(c => c.LegalId == kaiLegalId && c.DeletedAt == null);

            if (company is null)
            {
                company = await _company.CreateCompany(new UpsertCompanyDTO
                {
                    Name = "KAI Construcciones",
                    LegalId = kaiLegalId,
                    CountryCode = "CR",
                    Status = EntitiesStatus.Active
                });
            }

            await SeedKaiStandardHolidays(company.Uuid);

            var adminRole = await _db.Roles
                .AsNoTracking()
                .FirstAsync(r => r.Name == "Admin" && r.DeletedAt == null);

            var person = await _db.People
                .FirstOrDefaultAsync(p => p.Email == adminEmail && p.DeletedAt == null);

            if (person is null)
            {
                person = await _person.CreatePerson(new UpsertPersonDTO
                {
                    NationalId = "111111111",
                    FirstName = "Admin",
                    LastName = "KAI",
                    Email = adminEmail,
                    Phone = "88880000"
                });
            }

            var employee = await _db.Employees
                .FirstOrDefaultAsync(e => e.CompanyUuid == company.Uuid && e.PersonUuid == person.Uuid && e.DeletedAt == null);

            if (employee is null)
            {
                employee = await _employee.CreateEmployee(new Aplicacion.DTOs.Employee.UpsertEmployeeDTO
                {
                    CompanyUuid = company.Uuid,
                    PersonUuid = person.Uuid,
                    DepartmentUuid = null,
                    JobPositionUuid = null,
                    HireDate = DateOnly.FromDateTime(DateTime.UtcNow),
                    Status = EntitiesStatus.Active
                });
            }

            var accountExists = await _db.Accounts
                .AnyAsync(a => a.CompanyUuid == company.Uuid && a.PersonUuid == person.Uuid && a.DeletedAt == null);

            if (!accountExists)
            {
                await _account.CreateAccount(new CreateAccountDTO
                {
                    CompanyUuid = company.Uuid,
                    PersonUuid = person.Uuid,
                    EmployeeUuid = employee.Uuid,
                    RoleUuid = adminRole.Uuid,
                    Password = adminPassword,
                    Status = EntitiesStatus.Active
                });
            }
        }

        private async Task SeedKaiStandardHolidays(Guid companyUuid)
        {
            var year = DateTime.UtcNow.Year;

            var standardHolidays = new List<(int Month, int Day, string Name, bool IsMandatory)>
            {
                (1, 1, "Año Nuevo", true),
                (4, 11, "Día de Juan Santamaría", true),
                (5, 1, "Día del Trabajador", true),
                (7, 25, "Anexión de Nicoya", true),
                (8, 2, "Día de la Virgen de los Ángeles", false),
                (8, 15, "Día de la Madre", true),
                (8, 31, "Día de la Persona Negra y la Cultura Afrocostarricense", false),
                (9, 15, "Día de la Independencia", true),
                (12, 1, "Día de la Abolición del Ejército", false),
                (12, 25, "Navidad", true)
            };

            foreach (var item in standardHolidays)
            {
                var date = new DateOnly(year, item.Month, item.Day);

                var exists = await _db.Holidays.AnyAsync(h =>
                    h.CompanyUuid == companyUuid &&
                    h.Date == date &&
                    h.DeletedAt == null);

                if (exists)
                    continue;

                _db.Holidays.Add(new Holiday
                {
                    Uuid = Guid.CreateVersion7(),
                    CompanyUuid = companyUuid,
                    Date = date,
                    Name = item.Name,
                    IsMandatory = item.IsMandatory,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();
        }
    }
}
