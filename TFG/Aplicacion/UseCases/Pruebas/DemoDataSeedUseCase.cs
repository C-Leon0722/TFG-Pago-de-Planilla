using Aplicacion.DTOs;
using Aplicacion.DTOs.Employee.LeaveRequested;
using Aplicacion.DTOs.Holidays;
using Aplicacion.DTOs.Payrolls;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;

namespace Aplicacion.Pruebas
{
    public class DemoDataSeedUseCase
    {
        private readonly TFGContext _db;
        private readonly SystemSeedUseCase _systemSeed;
        private readonly CompanyUseCase _company;
        private readonly PersonUseCase _person;
        private readonly EmployeeUseCase _employee;
        private readonly AccountUseCase _account;
        private readonly EmploymentContractUseCase _contract;
        private readonly WorkScheduleUseCase _workSchedule;
        private readonly OvertimeUseCase _overtime;
        private readonly EmployeeDeductionUseCase _employeeDeduction;
        private readonly DeductionTypeUseCase _deductionType;
        private readonly LeaveRequestUseCase _leaveRequest;
        private readonly HolidayUseCase _holiday;
        private readonly DepartmentUseCase _department;
        private readonly JobPositionUseCase _jobPosition;
        private readonly PayrollCalendarUseCase _payrollCalendar;
        private readonly PayrollPeriodUseCase _payrollPeriod;
        private readonly PayrollUseCase _payroll;
        private readonly PayslipUseCase _payslip;

        public DemoDataSeedUseCase(
            TFGContext db,
            SystemSeedUseCase systemSeed,
            CompanyUseCase company,
            PersonUseCase person,
            EmployeeUseCase employee,
            AccountUseCase accountUseCase,
            EmploymentContractUseCase contract,
            WorkScheduleUseCase workScheduleUseCase,
            OvertimeUseCase overtimeUseCase,
            EmployeeDeductionUseCase employeeDeductionUseCase,
            DeductionTypeUseCase deductionType,
            LeaveRequestUseCase leaveRequest,
            HolidayUseCase holidayUseCase,
            DepartmentUseCase departmentUseCase,
            JobPositionUseCase jobPositionUseCase,
            PayrollCalendarUseCase payrollCalendarUseCase,
            PayrollPeriodUseCase payrollPeriodUseCase,
            PayrollUseCase payrollUseCase,
            PayslipUseCase payslipUseCase)
        {
            _db = db;
            _systemSeed = systemSeed;
            _company = company;
            _person = person;
            _employee = employee;
            _account = accountUseCase;
            _contract = contract;
            _workSchedule = workScheduleUseCase;
            _overtime = overtimeUseCase;
            _employeeDeduction = employeeDeductionUseCase;
            _deductionType = deductionType;
            _leaveRequest = leaveRequest;
            _holiday = holidayUseCase;
            _department = departmentUseCase;
            _jobPosition = jobPositionUseCase;
            _payrollCalendar = payrollCalendarUseCase;
            _payrollPeriod = payrollPeriodUseCase;
            _payroll = payrollUseCase;
            _payslip = payslipUseCase;
        }

        public async Task<DemoSeedResultDTO> SeedDemo()
        {
            await _systemSeed.SeedAll();

            // Usar la empresa existente "Kai Construcciones S.A"
            var companyUuid = Guid.Parse("019cc6fc-ad07-7747-9787-e5fe172388b3");
            var company = await _db.Companies.FirstOrDefaultAsync(c => c.Uuid == companyUuid && c.DeletedAt == null);

            if (company == null)
            {
                throw new Exception($"La empresa 'Kai Construcciones S.A' con UUID {companyUuid} no existe en la base de datos.");
            }

            // Departamentos
            var operationsDepartment = await _department.CreateDepartment(new()
            {
                CompanyUuid = company.Uuid,
                Name = "Operaciones",
                Status = EntitiesStatus.Active
            });

            var hrDepartment = await _department.CreateDepartment(new()
            {
                CompanyUuid = company.Uuid,
                Name = "Recursos Humanos",
                Status = EntitiesStatus.Active
            });

            var financeDepartment = await _department.CreateDepartment(new()
            {
                CompanyUuid = company.Uuid,
                Name = "Finanzas",
                Status = EntitiesStatus.Active
            });

            // Puestos
            var supervisorPosition = await _jobPosition.CreateJobPosition(new()
            {
                CompanyUuid = company.Uuid,
                Name = "Supervisor",
                Status = EntitiesStatus.Active
            });

            var analystPosition = await _jobPosition.CreateJobPosition(new()
            {
                CompanyUuid = company.Uuid,
                Name = "Analista",
                Status = EntitiesStatus.Active
            });

            var coordinatorPosition = await _jobPosition.CreateJobPosition(new()
            {
                CompanyUuid = company.Uuid,
                Name = "Coordinador",
                Status = EntitiesStatus.Active
            });

            var assistantPosition = await _jobPosition.CreateJobPosition(new()
            {
                CompanyUuid = company.Uuid,
                Name = "Asistente",
                Status = EntitiesStatus.Active
            });

            // Horarios
            var diurna = await _workSchedule.CreateIfNotExists(
                "Jornada Diurna",
                48,
                new TimeOnly(8, 0),
                new TimeOnly(17, 0),
                "Horario diurno estándar según Código de Trabajo CR",
                "L,Ma,Mi,J,V");

            var mixta = await _workSchedule.CreateIfNotExists(
                "Jornada Mixta",
                42,
                new TimeOnly(13, 0),
                new TimeOnly(21, 0),
                "Horario mixto según Código de Trabajo CR",
                "L,Ma,Mi,J,V,S");

            var roleDirector = await _db.Roles.AsNoTracking().FirstAsync(r => r.Name == "Director de Departamento" && r.DeletedAt == null);
            var roleRRHH = await _db.Roles.AsNoTracking().FirstAsync(r => r.Name == "RRHH" && r.DeletedAt == null);
            var roleColaborador = await _db.Roles.AsNoTracking().FirstAsync(r => r.Name == "Colaborador" && r.DeletedAt == null);

            var demoUsers = new List<DemoSeedUserAccessDTO>();

            // Empleado 1: Director con 3 años de antigüedad
            var emp1 = await CreateEmployeeWithContract(
                company.Uuid,
                operationsDepartment.Uuid,
                supervisorPosition.Uuid,
                "Juan",
                "Pérez",
                $"juan.director@kai.cr",
                "101230456",
                36,
                2500000m,
                diurna.Uuid,
                roleDirector.Uuid,
                "Demo123!");
            demoUsers.Add(emp1.Access);

            // Empleado 2: RRHH con 2.5 años de antigüedad
            var emp2 = await CreateEmployeeWithContract(
                company.Uuid,
                hrDepartment.Uuid,
                coordinatorPosition.Uuid,
                "María",
                "González",
                $"maria.rrhh@kai.cr",
                "202340567",
                30,
                1750000m,
                diurna.Uuid,
                roleRRHH.Uuid,
                "Demo123!");
            demoUsers.Add(emp2.Access);

            // Empleado 3: Colaborador con 2 años de antigüedad
            var emp3 = await CreateEmployeeWithContract(
                company.Uuid,
                operationsDepartment.Uuid,
                analystPosition.Uuid,
                "Carlos",
                "Rojas",
                $"carlos.colab@kai.cr",
                "303450678",
                24,
                980000m,
                mixta.Uuid,
                roleColaborador.Uuid,
                "Demo123!");
            demoUsers.Add(emp3.Access);

            // Empleado 4: Colaborador reciente (6 meses)
            var emp4 = await CreateEmployeeWithContract(
                company.Uuid,
                financeDepartment.Uuid,
                assistantPosition.Uuid,
                "Ana",
                "Martínez",
                $"ana.nueva@kai.cr",
                "404560789",
                6,
                380000m,
                diurna.Uuid,
                roleColaborador.Uuid,
                "Demo123!");
            demoUsers.Add(emp4.Access);

            // Empleado 5: Colaborador antiguo (3 años)
            var emp5 = await CreateEmployeeWithContract(
                company.Uuid,
                financeDepartment.Uuid,
                analystPosition.Uuid,
                "Luis",
                "Hernández",
                $"luis.senior@kai.cr",
                "505670890",
                36,
                1200000m,
                diurna.Uuid,
                roleColaborador.Uuid,
                "Demo123!");
            demoUsers.Add(emp5.Access);

            // Seed asistencias para todos con perfiles variados
            await SeedAttendance(emp1.Employee.Uuid, diurna.DayStart, missingEvery: 9999, incompleteEvery: 9999, lateEvery: 9999, daysBack: 1095); // muy puntual
            await SeedAttendance(emp2.Employee.Uuid, diurna.DayStart, missingEvery: 40, incompleteEvery: 25, lateEvery: 20, daysBack: 900); // pocos retrasos
            await SeedAttendance(emp3.Employee.Uuid, mixta.DayStart, missingEvery: 18, incompleteEvery: 15, lateEvery: 10, daysBack: 730); // variable
            await SeedAttendance(emp4.Employee.Uuid, diurna.DayStart, missingEvery: 9999, incompleteEvery: 9999, lateEvery: 9999, daysBack: 180); // al pie de la letra
            await SeedAttendance(emp5.Employee.Uuid, diurna.DayStart, missingEvery: 25, incompleteEvery: 18, lateEvery: 12, daysBack: 1095); // algunos retrasos

            // Horas extra: solo algunos colaboradores
            await SeedOvertime(emp2.Employee.Uuid);
            await SeedOvertime(emp3.Employee.Uuid);
            await SeedOvertime(emp5.Employee.Uuid);

            // Deducciones voluntarias con variabilidad
            await SeedEmployeeDeductions(emp1.Employee.Uuid, salaryReference: 2500000m, includeAsoc: true, includeAhorro: true, includeToolLoss: false);
            await SeedEmployeeDeductions(emp2.Employee.Uuid, salaryReference: 1750000m, includeAsoc: false, includeAhorro: true, includeToolLoss: true);
            await SeedEmployeeDeductions(emp3.Employee.Uuid, salaryReference: 980000m, includeAsoc: true, includeAhorro: false, includeToolLoss: true);
            await SeedEmployeeDeductions(emp4.Employee.Uuid, salaryReference: 380000m, includeAsoc: false, includeAhorro: false, includeToolLoss: false);
            await SeedEmployeeDeductions(emp5.Employee.Uuid, salaryReference: 1200000m, includeAsoc: true, includeAhorro: true, includeToolLoss: true);

            // Solicitudes de permisos/vacaciones
            await SeedLeaveRequests(emp1.Employee.Uuid);
            await SeedLeaveRequests(emp2.Employee.Uuid);
            await SeedLeaveRequests(emp3.Employee.Uuid);
            await SeedLeaveRequests(emp4.Employee.Uuid);
            await SeedLeaveRequests(emp5.Employee.Uuid);

            // Feriados
            await SeedHolidays(company.Uuid);

            // Calendario de nómina y períodos históricos (últimos 3 años)
            await SeedPayrollData(company.Uuid);

            // Ejecutar planillas históricas (últimos 6 períodos)
            await ExecuteHistoricalPayrolls(company.Uuid);

            // Bonos por rendimiento y ajustes puntuales de deducción para datos demo completos
            await SeedCollaboratorBonuses(new[]
            {
                emp1.Employee.Uuid,
                emp3.Employee.Uuid,
                emp5.Employee.Uuid
            });

            return new DemoSeedResultDTO
            {
                CompanyUuid = company.Uuid,
                CompanyName = company.Name,
                GeneratedAtUtc = DateTime.UtcNow,
                Users = demoUsers
            };
        }

        public async Task ResetDemoDataKeepingSystemSeedAsync()
        {
            // Orden de eliminación: de más dependiente a menos dependiente
            
            // 1. Eliminar datos de planillas (más dependientes)
            await _db.PayslipDeductions.ExecuteDeleteAsync();
            await _db.PayslipEarnings.ExecuteDeleteAsync();
            await _db.Payslips.ExecuteDeleteAsync();
            await _db.PayrollRuns.ExecuteDeleteAsync();
            await _db.PayrollPeriods.ExecuteDeleteAsync();
            await _db.PayrollCalendars.ExecuteDeleteAsync();

            // 2. Eliminar datos de tiempo trabajado
            await _db.OvertimeEntries.ExecuteDeleteAsync();
            await _db.OvertimeRequests.ExecuteDeleteAsync();

            // 3. Eliminar permisos y adjuntos
            await _db.LeaveAttachments.ExecuteDeleteAsync();
            await _db.LeaveRequests.ExecuteDeleteAsync();

            // 4. Eliminar asistencias y deducciones de empleados
            await _db.Attendances.ExecuteDeleteAsync();
            await _db.EmployeeDeductions.ExecuteDeleteAsync();
            await _db.EmploymentContracts.ExecuteDeleteAsync();
            await _db.BonusRecords.ExecuteDeleteAsync();
            await _db.Terminations.ExecuteDeleteAsync();

            // 5. Eliminar feriados de la empresa (no son datos del sistema)
            await _db.Holidays.ExecuteDeleteAsync();

            // 6. Eliminar cuentas de usuario EXCEPTO admin@kaiconstrucciones.cr
            var adminEmail = "admin@kaiconstrucciones.cr";
            var adminPerson = await _db.People
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Email == adminEmail && p.DeletedAt == null);

            Guid? adminPersonUuid = adminPerson?.Uuid;
            Guid? adminEmployeeUuid = null;

            if (adminPersonUuid.HasValue)
            {
                var adminEmployee = await _db.Employees
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.PersonUuid == adminPersonUuid.Value && e.DeletedAt == null);
                
                adminEmployeeUuid = adminEmployee?.Uuid;

                // Eliminar tokens y credenciales de cuentas demo
                var demoAccountUuids = await _db.Accounts
                    .AsNoTracking()
                    .Where(a => a.PersonUuid != adminPersonUuid.Value)
                    .Select(a => a.Uuid)
                    .ToListAsync();

                await _db.AccountCredentials
                    .Where(ac => demoAccountUuids.Contains(ac.AccountUuid))
                    .ExecuteDeleteAsync();

                await _db.AccountTokens
                    .Where(at => demoAccountUuids.Contains(at.AccountUuid))
                    .ExecuteDeleteAsync();

                // Eliminar cuentas demo
                await _db.Accounts
                    .Where(a => a.PersonUuid != adminPersonUuid.Value)
                    .ExecuteDeleteAsync();
            }
            else
            {
                // Si no existe admin, eliminar todo
                await _db.AccountCredentials.ExecuteDeleteAsync();
                await _db.AccountTokens.ExecuteDeleteAsync();
                await _db.Accounts.ExecuteDeleteAsync();
            }

            // 7. Eliminar empleados y personas EXCEPTO admin
            if (adminPersonUuid.HasValue)
            {
                await _db.Employees
                    .Where(e => e.PersonUuid != adminPersonUuid.Value)
                    .ExecuteDeleteAsync();
                
                await _db.People
                    .Where(p => p.Uuid != adminPersonUuid.Value)
                    .ExecuteDeleteAsync();
            }
            else
            {
                await _db.Employees.ExecuteDeleteAsync();
                await _db.People.ExecuteDeleteAsync();
            }

            // 8. Eliminar puestos y departamentos de Kai Construcciones (son demo)
            var kaiCompanyUuid = Guid.Parse("019B68D3-D359-79F9-8B9B-78BF4685A07A");
            
            await _db.JobPositions
                .Where(jp => jp.CompanyUuid == kaiCompanyUuid && jp.DeletedAt == null)
                .ExecuteDeleteAsync();
            
            await _db.Departments
                .Where(d => d.CompanyUuid == kaiCompanyUuid && d.DeletedAt == null)
                .ExecuteDeleteAsync();

            // 9. Eliminar tipos de deducciones DEMO (no estatutarias)
            // Las estatutarias del sistema tienen códigos específicos
            var systemDeductionCodes = new []
            {
                "CCSS_SEM",
                "CCSS_IVM",
                "BANCO_POPULAR_EMP",
                "CCSS_BPOP_TOTAL",
                "RENTA",
                "CCSS_SEM_EMPLOYER",
                "CCSS_IVM_EMPLOYER",
                "BANCO_POPULAR_PATRONO"
            };

            await _db.DeductionTypes
                .Where(dt => !systemDeductionCodes.Contains(dt.Code))
                .ExecuteDeleteAsync();

            // 10. NO eliminar otras empresas (por si hay producción)
            // NO eliminar Companies en absoluto

            // ⚠️ PRESERVAR DATOS DEL SISTEMA (SystemSeed):
            // ✅ LeaveTypes (tipos de permisos) - CONSERVADOS
            // ✅ WorkSchedules (horarios estándar) - CONSERVADOS
            // ✅ DeductionTypes estatutarios - CONSERVADOS
            // ✅ EarningTypes (BASE, OT, HOLIDAY, BONUS) - CONSERVADOS
            // ✅ Roles (Admin, RRHH, Director, Colaborador) - CONSERVADOS
            // ✅ Empresa Kai Construcciones - CONSERVADA
            // ✅ Admin user - CONSERVADO

            await _db.SaveChangesAsync();

            await _systemSeed.SeedAll();
        }

        public async Task HardDeleteDemoDataKeepingSystemSeedAsync()
        {
            await ResetDemoDataKeepingSystemSeedAsync();
        }

        public async Task NukeDatabaseHardDeleteEverything()
        {
            // ⚠️⚠️⚠️ ADVERTENCIA: Este método elimina ABSOLUTAMENTE TODO ⚠️⚠️⚠️
            // Solo usar en desarrollo para empezar desde cero

            await _db.PayslipDeductions.ExecuteDeleteAsync();
            await _db.PayslipEarnings.ExecuteDeleteAsync();
            await _db.Payslips.ExecuteDeleteAsync();
            await _db.PayrollRuns.ExecuteDeleteAsync();
            await _db.PayrollPeriods.ExecuteDeleteAsync();
            await _db.PayrollCalendars.ExecuteDeleteAsync();

            await _db.OvertimeEntries.ExecuteDeleteAsync();
            await _db.OvertimeRequests.ExecuteDeleteAsync();

            await _db.LeaveAttachments.ExecuteDeleteAsync();
            await _db.LeaveRequests.ExecuteDeleteAsync();

            await _db.Attendances.ExecuteDeleteAsync();
            await _db.EmployeeDeductions.ExecuteDeleteAsync();
            await _db.EmploymentContracts.ExecuteDeleteAsync();
            await _db.BonusRecords.ExecuteDeleteAsync();
            await _db.Terminations.ExecuteDeleteAsync();
            await _db.Holidays.ExecuteDeleteAsync();

            await _db.AccountCredentials.ExecuteDeleteAsync();
            await _db.AccountTokens.ExecuteDeleteAsync();
            await _db.Accounts.ExecuteDeleteAsync();

            await _db.Employees.ExecuteDeleteAsync();
            await _db.People.ExecuteDeleteAsync();
            await _db.JobPositions.ExecuteDeleteAsync();
            await _db.Departments.ExecuteDeleteAsync();
            await _db.Companies.ExecuteDeleteAsync();

            await _db.LeaveTypes.ExecuteDeleteAsync();
            await _db.WorkSchedules.ExecuteDeleteAsync();
            await _db.DeductionTypes.ExecuteDeleteAsync();
            await _db.EarningTypes.ExecuteDeleteAsync();
            await _db.Roles.ExecuteDeleteAsync();

            await _db.SaveChangesAsync();
        }

        private async Task<DemoSeedEmployeeContext> CreateEmployeeWithContract(
            Guid companyUuid,
            Guid departmentUuid,
            Guid jobPositionUuid,
            string firstName,
            string lastName,
            string email,
            string nationalIdPrefix,
            int hireMonthsAgo,
            decimal salary,
            Guid scheduleUuid,
            Guid roleUuid,
            string password)
        {
            var person = await _person.CreatePerson(new()
            {
                NationalId = $"{nationalIdPrefix}-{Guid.NewGuid():N}"[..18],
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                Phone = "88888888"
            });

            var hireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-hireMonthsAgo));

            var employee = await _employee.CreateEmployee(new()
            {
                CompanyUuid = companyUuid,
                PersonUuid = person.Uuid,
                DepartmentUuid = departmentUuid,
                JobPositionUuid = jobPositionUuid,
                HireDate = hireDate,
                Status = EntitiesStatus.Active
            });

            await _contract.Create(new()
            {
                EmployeeUuid = employee.Uuid,
                SalaryType = "MONTHLY",
                BaseSalary = salary,
                PayFrequency = "BIWEEKLY",
                Currency = "CRC",
                StartDate = hireDate,
                EndDate = null,
                WorkScheduleUuid = scheduleUuid
            });

            await _account.CreateAccount(new()
            {
                CompanyUuid = companyUuid,
                PersonUuid = person.Uuid,
                EmployeeUuid = employee.Uuid,
                RoleUuid = roleUuid,
                Password = password,
                Status = EntitiesStatus.Active
            });

            return new DemoSeedEmployeeContext
            {
                Employee = employee,
                Access = new DemoSeedUserAccessDTO
                {
                    UserName = $"{firstName} {lastName}",
                    Email = email,
                    Password = password
                }
            };
        }

        private async Task SeedAttendance(Guid employeeUuid, TimeOnly dayStart, int missingEvery, int incompleteEvery, int lateEvery, int daysBack = 730)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            for (var i = 1; i <= daysBack; i++)
            {
                var date = today.AddDays(-i);
                var dayOfWeek = date.DayOfWeek;

                if (dayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                    continue;

                if (i % missingEvery == 0)
                    continue;

                var exists = await _db.Attendances.AnyAsync(a => a.EmployeeUuid == employeeUuid && a.WorkDate == date && a.DeletedAt == null);
                if (exists)
                    continue;

                var isLate = i % lateEvery == 0;
                var isIncomplete = i % incompleteEvery == 0;

                var checkInLocal = date.ToDateTime(dayStart).AddMinutes(isLate ? 25 : -5);
                var checkOutLocal = isIncomplete ? (DateTime?)null : checkInLocal.AddHours(8);

                var checkInUtc = DateTime.SpecifyKind(checkInLocal, DateTimeKind.Utc);
                DateTime? checkOutUtc = checkOutLocal.HasValue ? DateTime.SpecifyKind(checkOutLocal.Value, DateTimeKind.Utc) : null;

                _db.Attendances.Add(new Attendance
                {
                    Uuid = Guid.CreateVersion7(),
                    EmployeeUuid = employeeUuid,
                    WorkDate = date,
                    CheckIn = checkInUtc,
                    CheckOut = checkOutUtc,
                    HoursWorked = checkOutUtc.HasValue ? Math.Round((decimal)(checkOutUtc.Value - checkInUtc).TotalHours, 2) : null,
                    Status = "DEMO",
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();
        }

        private async Task SeedOvertime(Guid employeeUuid)
        {
            var attendanceDates = await _db.Attendances
                .AsNoTracking()
                .Where(a => a.EmployeeUuid == employeeUuid && a.DeletedAt == null && a.CheckIn != null && a.CheckOut != null)
                .OrderByDescending(a => a.WorkDate)
                .Select(a => a.WorkDate)
                .Take(10)
                .ToListAsync();

            if (attendanceDates.Count < 2)
                return;

            await _overtime.RequestOvertime(employeeUuid, attendanceDates[0], 2, OvertimeRateType.Extra15);
            await _overtime.RequestOvertime(employeeUuid, attendanceDates[1], 3, OvertimeRateType.Double);

            var pending = await _db.OvertimeRequests
                .Where(o => o.EmployeeUuid == employeeUuid && o.Status == EntitiesStatus.Pending && o.DeletedAt == null)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            if (pending.Count > 0)
                await _overtime.Approve(pending[0].Uuid, 2);

            if (pending.Count > 1)
                await _overtime.Reject(pending[1].Uuid);
        }

        private async Task SeedEmployeeDeductions(Guid employeeUuid, decimal salaryReference, bool includeAsoc = true, bool includeAhorro = true, bool includeToolLoss = true)
        {
            // Deducción porcentual: Asociación Solidarista 5%
            if (includeAsoc)
            {
                await _deductionType.CreateIfNotExists("ASOC_SOL_5%", "Asociación Solidarista", "EMPLOYEE");
                var asoc = await _deductionType.GetByCode("ASOC_SOL_5%");

                await _employeeDeduction.Create(new()
                {
                    EmployeeUuid = employeeUuid,
                    DeductionTypeUuid = asoc.Uuid,
                    Amount = 1m,
                    StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-12)),
                    EndDate = null,
                    Frequency = "BIWEEKLY",
                    Status = EntitiesStatus.Active
                });
            }

            // Deducción porcentual: Ahorro Voluntario 3%
            if (includeAhorro)
            {
                await _deductionType.CreateIfNotExists("AHORRO_VOL_3%", "Ahorro Voluntario", "EMPLOYEE");
                var ahorro = await _deductionType.GetByCode("AHORRO_VOL_3%");

                await _employeeDeduction.Create(new()
                {
                    EmployeeUuid = employeeUuid,
                    DeductionTypeUuid = ahorro.Uuid,
                    Amount = 1m,
                    StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6)),
                    EndDate = null,
                    Frequency = "BIWEEKLY",
                    Status = EntitiesStatus.Active
                });
            }

            // Deducción fija recurrente: Préstamo mensual
            if (salaryReference >= 850000m)
            {
                await _deductionType.CreateIfNotExists("PRESTAMO_FIJO", "Préstamo Personal", "EMPLOYEE");
                var prestamo = await _deductionType.GetByCode("PRESTAMO_FIJO");

                await _employeeDeduction.Create(new()
                {
                    EmployeeUuid = employeeUuid,
                    DeductionTypeUuid = prestamo.Uuid,
                    Amount = 50000m,
                    StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-8)),
                    EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(4)),
                    Frequency = "BIWEEKLY",
                    Status = EntitiesStatus.Active
                });
            }

            // Deducción fija de un solo período: Herramienta perdida
            if (includeToolLoss)
            {
                await _deductionType.CreateIfNotExists("HERR_PERDIDA", "Rebajo por herramienta perdida", "EMPLOYEE");
                var herramientaPerdida = await _deductionType.GetByCode("HERR_PERDIDA");
                var singlePeriodStart = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10));
                var singlePeriodEnd = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(4));

                await _employeeDeduction.Create(new()
                {
                    EmployeeUuid = employeeUuid,
                    DeductionTypeUuid = herramientaPerdida.Uuid,
                    Amount = Math.Round(Math.Max(8000m, salaryReference * 0.01m), 2),
                    StartDate = singlePeriodStart,
                    EndDate = singlePeriodEnd,
                    Frequency = "BIWEEKLY",
                    Status = EntitiesStatus.Active
                });
            }
        }

        private async Task SeedLeaveRequests(Guid employeeUuid)
        {
            var vacLeaveType = await _leaveRequest.GetLeaveTypeUuidByCode("VAC");
            var permisoPagadoType = await _leaveRequest.GetLeaveTypeUuidByCode("PPAG");
            var permisoNoPagadoType = await _leaveRequest.GetLeaveTypeUuidByCode("PNPAG");

            if (!vacLeaveType.HasValue || !permisoPagadoType.HasValue || !permisoNoPagadoType.HasValue)
                return;

            // Solicitud APROBADA (futura - próximas vacaciones)
            await _leaveRequest.RequestVacations(employeeUuid, new CreateLeaveRequestDTO
            {
                LeaveTypeUuid = vacLeaveType.Value,
                StartDate = DateTime.UtcNow.AddDays(15),
                EndDate = DateTime.UtcNow.AddDays(19),
                Reason = "Vacaciones de verano"
            });

            // Solicitud PENDIENTE (futura)
            await _leaveRequest.RequestVacations(employeeUuid, new CreateLeaveRequestDTO
            {
                LeaveTypeUuid = permisoPagadoType.Value,
                StartDate = DateTime.UtcNow.AddDays(5),
                EndDate = DateTime.UtcNow.AddDays(5),
                Reason = "Cita médica importante"
            });

            // Solicitud RECHAZADA (futura)
            await _leaveRequest.RequestVacations(employeeUuid, new CreateLeaveRequestDTO
            {
                LeaveTypeUuid = permisoNoPagadoType.Value,
                StartDate = DateTime.UtcNow.AddDays(25),
                EndDate = DateTime.UtcNow.AddDays(27),
                Reason = "Asunto personal"
            });

            // Aprobar la primera solicitud
            var toApprove = await _db.LeaveRequests
                .Where(lr => lr.EmployeeUuid == employeeUuid && lr.Reason == "Vacaciones de verano" && lr.Status == EntitiesStatus.Pending)
                .OrderByDescending(lr => lr.CreatedAt)
                .FirstOrDefaultAsync();

            if (toApprove is not null)
            {
                toApprove.Status = EntitiesStatus.Approved;
                toApprove.ApprovedAt = DateTime.UtcNow;
                toApprove.ApprovedBy = "SYSTEM_SEED";
                await _db.SaveChangesAsync();
            }

            // Rechazar la tercera solicitud
            var toReject = await _db.LeaveRequests
                .Where(lr => lr.EmployeeUuid == employeeUuid && lr.Reason == "Asunto personal" && lr.Status == EntitiesStatus.Pending)
                .OrderByDescending(lr => lr.CreatedAt)
                .FirstOrDefaultAsync();

            if (toReject is not null)
            {
                toReject.Status = EntitiesStatus.Rejected;
                await _db.SaveChangesAsync();
            }
        }

        private async Task SeedHolidays(Guid companyUuid)
        {
            var year = DateTime.UtcNow.Year;
            var previousYear = year - 1;
            var nextYear = year + 1;

            // Feriados oficiales de Costa Rica (año actual)
            var holidays = new List<(int year, int month, int day, string name, bool mandatory)>
            {
                (year, 1, 1, "Año Nuevo", true),
                (year, 4, 11, "Día de Juan Santamaría", true),
                (year, 5, 1, "Día Internacional del Trabajo", true),
                (year, 7, 25, "Anexión del Partido de Nicoya", true),
                (year, 8, 2, "Virgen de los Ángeles", true),
                (year, 8, 15, "Día de la Madre", true),
                (year, 9, 15, "Día de la Independencia", true),
                (year, 12, 25, "Navidad", true),
                
                // Año anterior (para historial)
                (previousYear, 1, 1, "Año Nuevo", true),
                (previousYear, 4, 11, "Día de Juan Santamaría", true),
                (previousYear, 5, 1, "Día Internacional del Trabajo", true),
                (previousYear, 7, 25, "Anexión del Partido de Nicoya", true),
                (previousYear, 8, 2, "Virgen de los Ángeles", true),
                (previousYear, 8, 15, "Día de la Madre", true),
                (previousYear, 9, 15, "Día de la Independencia", true),
                (previousYear, 12, 25, "Navidad", true),
                
                // Próximo año (planificación)
                (nextYear, 1, 1, "Año Nuevo", true),
                (nextYear, 4, 11, "Día de Juan Santamaría", true),
                (nextYear, 5, 1, "Día Internacional del Trabajo", true),
                (nextYear, 7, 25, "Anexión del Partido de Nicoya", true),
                (nextYear, 8, 2, "Virgen de los Ángeles", true),
                (nextYear, 8, 15, "Día de la Madre", true),
                (nextYear, 9, 15, "Día de la Independencia", true),
                (nextYear, 12, 25, "Navidad", true)
            };

            foreach (var (y, m, d, name, mandatory) in holidays)
            {
                var exists = await _db.Holidays.AnyAsync(h => 
                    h.CompanyUuid == companyUuid && 
                    h.Date == new DateOnly(y, m, d) && 
                    h.DeletedAt == null);

                if (!exists)
                {
                    await _holiday.Create(new UpsertHolidayDTO 
                    { 
                        CompanyUuid = companyUuid, 
                        Date = new DateOnly(y, m, d), 
                        Name = name, 
                        IsMandatory = mandatory 
                    });
                }
            }
        }

        private async Task SeedPayrollData(Guid companyUuid)
        {
            var existingCalendar = await _db.PayrollCalendars
                .FirstOrDefaultAsync(pc => pc.CompanyUuid == companyUuid && pc.DeletedAt == null);

            if (existingCalendar != null)
                return;

            var calendar = await _payrollCalendar.Create(new UpsertPayrollCalendarDTO
            {
                CompanyUuid = companyUuid,
                Frequency = "BIWEEKLY",
                CutoffDay = 14,
                PayDay = 15,
                BonusStartMonth = 12,
                BonusStartDay = 1,
                BonusEndMonth = 11,
                BonusEndDay = 30
            });

            var start = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-3));
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var futureEnd = today.AddMonths(2);
            var periodNo = 1;

            var periodStart = start;
            while (periodStart <= futureEnd)
            {
                var periodEnd = periodStart.AddDays(14);
                var payDate = periodEnd.AddDays(1);

                await _payrollPeriod.Create(new CreatePayrollPeriodDTO
                {
                    CalendarUuid = calendar.Uuid,
                    PeriodNo = periodNo++,
                    StartDate = periodStart,
                    EndDate = periodEnd,
                    PayDate = payDate
                });

                periodStart = periodStart.AddDays(15);
            }
        }

        private async Task ExecuteHistoricalPayrolls(Guid companyUuid)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            // Obtener períodos históricos (EndDate < hoy) que NO han sido ejecutados
            var historicalPeriods = await _db.PayrollPeriods
                .Include(pp => pp.CalendarUu)
                .Where(pp => pp.CalendarUu.CompanyUuid == companyUuid && 
                             pp.EndDate < today && 
                             pp.DeletedAt == null)
                .OrderBy(pp => pp.StartDate)
                .ToListAsync();

            // Ejecutar los últimos 6 períodos históricos para tener planillas de muestra
            var periodsToExecute = historicalPeriods.TakeLast(6).ToList();

            foreach (var period in periodsToExecute)
            {
                // Verificar si ya se ejecutó este período
                var alreadyExecuted = await _db.PayrollRuns.AnyAsync(pr => 
                    pr.PeriodUuid == period.Uuid && 
                    pr.DeletedAt == null);

                if (!alreadyExecuted)
                {
                    try
                    {
                        await _payroll.ExecutePayroll(period.Uuid);
                    }
                    catch
                    {
                        // Si falla, continuar con el siguiente
                        continue;
                    }
                }
            }
        }

        private async Task SeedCollaboratorBonuses(IEnumerable<Guid> employeeUuids)
        {
            foreach (var employeeUuid in employeeUuids)
            {
                var recentPayslips = await _db.Payslips
                    .AsNoTracking()
                    .Where(p => p.EmployeeUuid == employeeUuid && p.DeletedAt == null)
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(2)
                    .ToListAsync();

                if (!recentPayslips.Any())
                    continue;

                // Bono por rendimiento en el período más reciente
                await _payslip.AddManualBonusAsync(recentPayslips[0].Uuid, 35000m, 1);

                // Bono adicional en el período anterior para tener variación histórica
                if (recentPayslips.Count > 1)
                    await _payslip.AddManualBonusAsync(recentPayslips[1].Uuid, 20000m, 1);
            }
        }

        private sealed class DemoSeedEmployeeContext
        {
            public Employee Employee { get; set; } = null!;
            public DemoSeedUserAccessDTO Access { get; set; } = new();
        }

        public sealed class DemoSeedResultDTO
        {
            public Guid CompanyUuid { get; set; }
            public string CompanyName { get; set; } = string.Empty;
            public DateTime GeneratedAtUtc { get; set; }
            public List<DemoSeedUserAccessDTO> Users { get; set; } = new();
        }

        public sealed class DemoSeedUserAccessDTO
        {
            public string UserName { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }
    }
}
