using Aplicacion.DTOs;
using Aplicacion.DTOs.Employee.LeaveRequested;
using Aplicacion.DTOs.Holidays;
using Aplicacion.DTOs.Payrolls;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;
using Infrastructura.Contexto;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace Aplicacion.Pruebas
{
    public class DemoDataSeedUseCase
    {
        private readonly TFGContext _db;
        private static readonly TimeZoneInfo BusinessTimeZone = ResolveBusinessTimeZone();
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

            // Usar la empresa creada por SystemSeed ("KAI Construcciones")
            var company = await _db.Companies
                .FirstOrDefaultAsync(c => c.LegalId == "KAI-LEGAL-001" && c.DeletedAt == null);

            if (company == null)
            {
                throw new Exception("La empresa 'KAI Construcciones' no existe. Ejecuta SystemSeed primero.");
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
                "Jornada Diurna (48h)",
                48,
                new TimeOnly(8, 0),
                new TimeOnly(17, 0),
                "Horario diurno estándar 48h semanales - lunes a sábado",
                "L,Ma,Mi,J,V,S");

            var mixta = await _workSchedule.CreateIfNotExists(
                "Jornada Mixta (42h)",
                42,
                new TimeOnly(13, 0),
                new TimeOnly(20, 0),
                "Horario mixto 42h semanales según Código de Trabajo CR",
                "L,Ma,Mi,J,V,S");

            var roleDirector = await _db.Roles.AsNoTracking().FirstAsync(r => r.Name == "Director de Departamento" && r.DeletedAt == null);
            var roleRRHH = await _db.Roles.AsNoTracking().FirstAsync(r => r.Name == "RRHH" && r.DeletedAt == null);
            var roleColaborador = await _db.Roles.AsNoTracking().FirstAsync(r => r.Name == "Colaborador" && r.DeletedAt == null);
            var roleAdmin = await _db.Roles.AsNoTracking().FirstAsync(r => r.Name == "Admin" && r.DeletedAt == null);

            var demoUsers = new List<DemoSeedUserAccessDTO>();

            // Empleado 1: Director - TRAMO 3 (₡2.500.000 > ₡2.364.000)
            // Caerá en tramo del 20% - RENTA alta
            var emp1 = await CreateEmployeeWithContract(
                company.Uuid,
                operationsDepartment.Uuid,
                supervisorPosition.Uuid,
                "Andres",
                "Segura",
                $"andres.segura@kai.cr",
                "101230456",
                36,
                45,
                2500000m,
                diurna.Uuid,
                roleDirector.Uuid,
                "Demo123!");
            demoUsers.Add(emp1.Access);

            // Empleado 2: RRHH - TRAMO 2 (₡1.750.000 entre ₡1.347.000 y ₡2.364.000)
            // Caerá en tramo del 15% - RENTA media-alta
            var emp2 = await CreateEmployeeWithContract(
                company.Uuid,
                hrDepartment.Uuid,
                coordinatorPosition.Uuid,
                "Carlos",
                "Fonseca",
                $"carlos.rrhh@kai.cr",
                "202340567",
                30,
                38,
                1750000m,
                diurna.Uuid,
                roleRRHH.Uuid,
                "Demo123!");
            demoUsers.Add(emp2.Access);

            // Empleado 3: Colaborador - TRAMO 2 (₡980.000 entre ₡918.000 y ₡1.347.000)
            // Caerá en tramo del 10% - RENTA baja
            var emp3 = await CreateEmployeeWithContract(
                company.Uuid,
                operationsDepartment.Uuid,
                analystPosition.Uuid,
                "Mario",
                "Fonseca",
                $"mario.colab@kai.cr",
                "303450678",
                24,
                29,
                980000m,
                mixta.Uuid,
                roleColaborador.Uuid,
                "Demo123!");
            demoUsers.Add(emp3.Access);

            // Empleado 4: Colaborador reciente - TRAMO 0 (₡380.000 < ₡918.000)
            // NO paga RENTA - salario bajo
            var emp4 = await CreateEmployeeWithContract(
                company.Uuid,
                financeDepartment.Uuid,
                assistantPosition.Uuid,
                "Wilberth",
                "Segura",
                $"will.nuevo@kai.cr",
                "404560789",
                6,
                24,
                650000m,
                diurna.Uuid,
                roleColaborador.Uuid,
                "Demo123!");
            demoUsers.Add(emp4.Access);

            // Empleado 5: Colaborador con horas extra frecuentes - TRAMO 2 
            // Con horas extra entrará al siguiente tramo
            var emp5 = await CreateEmployeeWithContract(
                company.Uuid,
                financeDepartment.Uuid,
                analystPosition.Uuid,
                "Luis",
                "Sanchez",
                $"luis.senior@kai.cr",
                "505670890",
                36,
                41,
                1250000m,
                diurna.Uuid,
                roleColaborador.Uuid,
                "Demo123!");
            demoUsers.Add(emp5.Access);

            var emp6 = await CreateEmployeeWithContract(
                company.Uuid,
                hrDepartment.Uuid,
                coordinatorPosition.Uuid,
                "Alexander",
                "Hidalgo",
                "alexander.hidalgo@kai.cr",
                "606780901",
                28,
                34,
                2100000m,
                diurna.Uuid,
                roleAdmin.Uuid,
                "Demo123!");
            demoUsers.Add(emp6.Access);

            var emp7 = await CreateEmployeeWithContract(
                company.Uuid,
                operationsDepartment.Uuid,
                assistantPosition.Uuid,
                "Bryan",
                "Solis",
                "bryan.solis@kai.cr",
                "707890123",
                14,
                27,
                850000m,
                mixta.Uuid,
                roleColaborador.Uuid,
                "Demo123!");
            demoUsers.Add(emp7.Access);

            var emp8 = await CreateEmployeeWithContract(
                company.Uuid,
                operationsDepartment.Uuid,
                analystPosition.Uuid,
                "Giacarlo",
                "Orozoco",
                "giacarlo.orozoco@kai.cr",
                "808901234",
                18,
                29,
                920000m,
                diurna.Uuid,
                roleColaborador.Uuid,
                "Demo123!");
            demoUsers.Add(emp8.Access);

            var emp9 = await CreateEmployeeWithContract(
                company.Uuid,
                financeDepartment.Uuid,
                assistantPosition.Uuid,
                "Josue",
                "Sedo",
                "josue.sedo@kai.cr",
                "909012345",
                10,
                25,
                780000m,
                diurna.Uuid,
                roleColaborador.Uuid,
                "Demo123!");
            demoUsers.Add(emp9.Access);

            // Asignar hijos y pareja a algunos colaboradores para créditos fiscales
            await AssignFamilyData(emp1.Employee.PersonUuid, validChildren: 2, spouseCredit: true);   // Andres: casado, 2 hijos
            await AssignFamilyData(emp2.Employee.PersonUuid, validChildren: 1, spouseCredit: true);   // Carlos: casado, 1 hijo
            await AssignFamilyData(emp3.Employee.PersonUuid, validChildren: 1, spouseCredit: false);  
            await AssignFamilyData(emp5.Employee.PersonUuid, validChildren: 0, spouseCredit: true);   // Luis: casado, sin hijos
            await AssignFamilyData(emp6.Employee.PersonUuid, validChildren: 0, spouseCredit: false);  // Alexander: soltero, 1 hijo
            await AssignFamilyData(emp7.Employee.PersonUuid, validChildren: 4, spouseCredit: true);   // Bryan: casado, 4 hijos
            // emp4 (Wilberth), emp8 (Giacarlo), emp9 (Josue) quedan sin datos familiares

            // Seed asistencias para todos con perfiles variados
            await SeedAttendance(emp1.Employee.Uuid, diurna.DayStart, missingEvery: 9999, incompleteEvery: 9999, lateEvery: 9999, daysBack: 1095);
            await SeedAttendance(emp2.Employee.Uuid, diurna.DayStart, missingEvery: 40, incompleteEvery: 25, lateEvery: 20, daysBack: 900);
            await SeedAttendance(emp3.Employee.Uuid, mixta.DayStart, missingEvery: 18, incompleteEvery: 15, lateEvery: 10, daysBack: 730);
            await SeedAttendance(emp4.Employee.Uuid, diurna.DayStart, missingEvery: 9999, incompleteEvery: 9999, lateEvery: 9999, daysBack: 180);
            await SeedAttendance(emp5.Employee.Uuid, diurna.DayStart, missingEvery: 9999, incompleteEvery: 9999, lateEvery: 9999, daysBack: 1095);
            await SeedAttendance(emp6.Employee.Uuid, diurna.DayStart, missingEvery: 9999, incompleteEvery: 9999, lateEvery: 9999, daysBack: 820);
            await SeedAttendance(emp7.Employee.Uuid, mixta.DayStart, missingEvery: 22, incompleteEvery: 18, lateEvery: 14, daysBack: 420);
            await SeedAttendance(emp8.Employee.Uuid, diurna.DayStart, missingEvery: 24, incompleteEvery: 16, lateEvery: 12, daysBack: 540);
            await SeedAttendance(emp9.Employee.Uuid, diurna.DayStart, missingEvery: 20, incompleteEvery: 17, lateEvery: 11, daysBack: 365);

            // Asistencia PERFECTA para período actual (para todos los empleados)
            await SeedPerfectAttendanceForCurrentPeriod(emp1.Employee.Uuid, diurna.DayStart);
            await SeedPerfectAttendanceForCurrentPeriod(emp2.Employee.Uuid, diurna.DayStart);
            await SeedPerfectAttendanceForCurrentPeriod(emp3.Employee.Uuid, mixta.DayStart);
            await SeedPerfectAttendanceForCurrentPeriod(emp4.Employee.Uuid, diurna.DayStart);
            await SeedPerfectAttendanceForCurrentPeriod(emp5.Employee.Uuid, diurna.DayStart);
            await SeedPerfectAttendanceForCurrentPeriod(emp6.Employee.Uuid, diurna.DayStart);
            await SeedPerfectAttendanceForCurrentPeriod(emp7.Employee.Uuid, mixta.DayStart);
            await SeedPerfectAttendanceForCurrentPeriod(emp8.Employee.Uuid, diurna.DayStart);
            await SeedPerfectAttendanceForCurrentPeriod(emp9.Employee.Uuid, diurna.DayStart);

            // Horas extra mejoradas: más datos en períodos históricos
            await SeedOvertimeHistorical(emp2.Employee.Uuid, periodCount: 10, avgHoursPerPeriod: 6);
            await SeedOvertimeHistorical(emp3.Employee.Uuid, periodCount: 8, avgHoursPerPeriod: 4);
            await SeedOvertimeHistorical(emp5.Employee.Uuid, periodCount: 15, avgHoursPerPeriod: 10);
            await SeedOvertimeHistorical(emp7.Employee.Uuid, periodCount: 9, avgHoursPerPeriod: 5);
            await SeedOvertimeHistorical(emp8.Employee.Uuid, periodCount: 7, avgHoursPerPeriod: 4);
            await SeedOvertimeHistorical(emp9.Employee.Uuid, periodCount: 8, avgHoursPerPeriod: 6);

            // Horas extra PENDIENTES del período current para simular aprobaciones
            await SeedOvertimeCurrentPeriodPending(emp1.Employee.Uuid); // Andrea tiene 2 solicitudes pendientes
            await SeedOvertimeCurrentPeriodPending(emp3.Employee.Uuid); // Maria tiene 3 solicitudes pendientes
            await SeedOvertimeCurrentPeriodPending(emp5.Employee.Uuid); // Luis tiene 4 solicitudes pendientes (hace muchas)
            await SeedOvertimeCurrentPeriodPending(emp7.Employee.Uuid); // Bryan tiene 3 solicitudes pendientes
            await SeedOvertimeCurrentPeriodPending(emp8.Employee.Uuid); // Giancarlo tiene 2 solicitudes pendientes
            await SeedOvertimeCurrentPeriodPending(emp9.Employee.Uuid); // Josue tiene 1 solicitud pendiente

            // Deducciones voluntarias con variabilidad
            await SeedEmployeeDeductions(emp1.Employee.Uuid, salaryReference: 2500000m, includeAsoc: true, includeAhorro: false, includeToolLoss: false);
            await SeedEmployeeDeductions(emp2.Employee.Uuid, salaryReference: 1750000m, includeAsoc: false, includeAhorro: false, includeToolLoss: false);
            await SeedEmployeeDeductions(emp3.Employee.Uuid, salaryReference: 980000m, includeAsoc: true, includeAhorro: false, includeToolLoss: false);
            await SeedEmployeeDeductions(emp4.Employee.Uuid, salaryReference: 650000m, includeAsoc: false, includeAhorro: false, includeToolLoss: true);
            await SeedEmployeeDeductions(emp5.Employee.Uuid, salaryReference: 1250000m, includeAsoc: true, includeAhorro: false, includeToolLoss: false);
            await SeedEmployeeDeductions(emp6.Employee.Uuid, salaryReference: 2100000m, includeAsoc: true, includeAhorro: false, includeToolLoss: false);
            await SeedEmployeeDeductions(emp7.Employee.Uuid, salaryReference: 850000m, includeAsoc: false, includeAhorro: false, includeToolLoss: false);
            await SeedEmployeeDeductions(emp8.Employee.Uuid, salaryReference: 920000m, includeAsoc: true, includeAhorro: false, includeToolLoss: false);
            await SeedEmployeeDeductions(emp9.Employee.Uuid, salaryReference: 780000m, includeAsoc: true, includeAhorro: false, includeToolLoss: false);

            // Feriados (antes de vacaciones para validación correcta)
            await SeedHolidays(company.Uuid);

            // Solicitudes históricas de permisos/vacaciones (pasadas, completadas)
            await SeedHistoricalLeaveRequests(emp1.Employee.Uuid);
            await SeedHistoricalLeaveRequests(emp2.Employee.Uuid);
            await SeedHistoricalLeaveRequests(emp3.Employee.Uuid);
            await SeedHistoricalLeaveRequests(emp5.Employee.Uuid);
            await SeedHistoricalLeaveRequests(emp7.Employee.Uuid);
            await SeedHistoricalLeaveRequests(emp8.Employee.Uuid);

            // Solicitudes de permisos/vacaciones (futuras)
            await SeedLeaveRequests(emp1.Employee.Uuid);
            await SeedLeaveRequests(emp2.Employee.Uuid);
            await SeedLeaveRequests(emp3.Employee.Uuid);
            await SeedLeaveRequests(emp4.Employee.Uuid);
            await SeedLeaveRequests(emp5.Employee.Uuid);
            await SeedLeaveRequests(emp7.Employee.Uuid);
            await SeedLeaveRequests(emp8.Employee.Uuid);
            await SeedLeaveRequests(emp9.Employee.Uuid);

            // Calendario de nómina y períodos históricos (últimos 2 años)
            await SeedPayrollData(company.Uuid);

            // Ejecutar TODAS las planillas históricas para tener datos completos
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

            // 8. Eliminar puestos y departamentos de la empresa demo
            var company = await _db.Companies
                .FirstOrDefaultAsync(c => c.LegalId == "KAI-LEGAL-001" && c.DeletedAt == null);
            
            if (company != null)
            {
                await _db.JobPositions
                    .Where(jp => jp.CompanyUuid == company.Uuid && jp.DeletedAt == null)
                    .ExecuteDeleteAsync();
                
                await _db.Departments
                    .Where(d => d.CompanyUuid == company.Uuid && d.DeletedAt == null)
                    .ExecuteDeleteAsync();
            }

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
            int ageYears,
            decimal salary,
            Guid scheduleUuid,
            Guid roleUuid,
            string password)
        {
            var dateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-ageYears).AddMonths(-3));

            var person = await _db.People
                .FirstOrDefaultAsync(p => p.Email == email);

            if (person == null)
            {
                person = await _person.CreatePerson(new()
                {
                    NationalId = nationalIdPrefix,
                    FirstName = firstName,
                    LastName = lastName,
                    Email = email,
                    Phone = "88888888",
                    DateOfBirth = dateOfBirth
                });
            }
            else
            {
                person.NationalId = nationalIdPrefix;
                person.FirstName = firstName;
                person.LastName = lastName;
                person.Phone = "88888888";
                person.DateOfBirth = dateOfBirth;
                person.DeletedAt = null;
                person.DeletedBy = null;
                person.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }

            var hireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-hireMonthsAgo));

            var employee = await _db.Employees
                .FirstOrDefaultAsync(e => e.CompanyUuid == companyUuid && e.PersonUuid == person.Uuid);

            if (employee == null)
            {
                employee = await _employee.CreateEmployee(new()
                {
                    CompanyUuid = companyUuid,
                    PersonUuid = person.Uuid,
                    DepartmentUuid = departmentUuid,
                    JobPositionUuid = jobPositionUuid,
                    HireDate = hireDate,
                    Status = EntitiesStatus.Active
                });
            }
            else
            {
                employee.DepartmentUuid = departmentUuid;
                employee.JobPositionUuid = jobPositionUuid;
                employee.HireDate = hireDate;
                employee.Status = EntitiesStatus.Active;
                employee.DeletedAt = null;
                employee.DeletedBy = null;
                employee.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }

            var activeContract = await _db.EmploymentContracts
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.EmployeeUuid == employee.Uuid &&
                    c.DeletedAt == null &&
                    c.Status == EntitiesStatus.Active &&
                    (c.EndDate == null || c.EndDate >= DateOnly.FromDateTime(DateTime.UtcNow)));

            if (activeContract == null)
            {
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
            }

            var account = await _db.Accounts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.EmployeeUuid == employee.Uuid);

            if (account == null)
            {
                await _account.CreateAccount(new()
                {
                    CompanyUuid = companyUuid,
                    PersonUuid = person.Uuid,
                    EmployeeUuid = employee.Uuid,
                    RoleUuid = roleUuid,
                    Password = password,
                    Status = EntitiesStatus.Active
                });
            }
            else
            {
                await _account.UpdateAccount(account.Uuid, new()
                {
                    CompanyUuid = companyUuid,
                    PersonUuid = person.Uuid,
                    EmployeeUuid = employee.Uuid,
                    RoleUuid = roleUuid,
                    Status = EntitiesStatus.Active
                });

                await _account.UpdatePassword(account.Uuid, password);
            }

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

            var employee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Uuid == employeeUuid);

            if (employee == null)
                return;

            var contract = await _db.EmploymentContracts
                .Include(c => c.WorkScheduleUu)
                .Where(c => c.EmployeeUuid == employeeUuid && c.DeletedAt == null)
                .OrderByDescending(c => c.StartDate)
                .FirstOrDefaultAsync();

            var workDays = new HashSet<DayOfWeek> { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
            
            if (contract?.WorkScheduleUu != null && !string.IsNullOrWhiteSpace(contract.WorkScheduleUu.DaysOfWeek))
            {
                workDays = ParseWorkDays(contract.WorkScheduleUu.DaysOfWeek);
            }

            for (var i = 1; i <= daysBack; i++)
            {
                var date = today.AddDays(-i);
                var dayOfWeek = date.DayOfWeek;

                if (date < employee.HireDate)
                    break;

                if (!workDays.Contains(dayOfWeek))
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

                var checkInUtc = ToUtcFromBusinessLocal(checkInLocal);
                DateTime? checkOutUtc = checkOutLocal.HasValue ? ToUtcFromBusinessLocal(checkOutLocal.Value) : null;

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

        private static HashSet<DayOfWeek> ParseWorkDays(string? daysOfWeek)
        {
            var result = new HashSet<DayOfWeek>();
            
            if (string.IsNullOrWhiteSpace(daysOfWeek))
                return result;

            var days = daysOfWeek.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            
            foreach (var day in days)
            {
                var normalized = day.ToUpperInvariant();
                var dayOfWeek = normalized switch
                {
                    "L" or "LU" or "LUN" or "LUNES" => DayOfWeek.Monday,
                    "MA" or "MAR" or "MARTES" => DayOfWeek.Tuesday,
                    "MI" or "MIE" or "MIÉRCOLES" or "MIERCOLES" => DayOfWeek.Wednesday,
                    "J" or "JU" or "JUE" or "JUEVES" => DayOfWeek.Thursday,
                    "V" or "VI" or "VIE" or "VIERNES" => DayOfWeek.Friday,
                    "S" or "SA" or "SÁB" or "SAB" or "SÁBADO" or "SABADO" => DayOfWeek.Saturday,
                    "D" or "DO" or "DOM" or "DOMINGO" => DayOfWeek.Sunday,
                    _ => (DayOfWeek?)null
                };

                if (dayOfWeek.HasValue)
                    result.Add(dayOfWeek.Value);
            }

            return result;
        }

        private async Task SeedPerfectAttendanceForCurrentPeriod(Guid employeeUuid, TimeOnly dayStart)
        {
            var currentPeriod = await _db.PayrollPeriods
                .AsNoTracking()
                .Where(p => p.DeletedAt == null)
                .OrderByDescending(p => p.StartDate)
                .FirstOrDefaultAsync();

            if (currentPeriod == null)
                return;

            var contract = await _db.EmploymentContracts
                .Include(c => c.WorkScheduleUu)
                .Where(c => c.EmployeeUuid == employeeUuid && c.DeletedAt == null)
                .OrderByDescending(c => c.StartDate)
                .FirstOrDefaultAsync();

            var workDays = new HashSet<DayOfWeek> { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
            
            if (contract?.WorkScheduleUu != null && !string.IsNullOrWhiteSpace(contract.WorkScheduleUu.DaysOfWeek))
            {
                workDays = ParseWorkDays(contract.WorkScheduleUu.DaysOfWeek);
            }

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var periodStart = currentPeriod.StartDate;
            var periodEnd = currentPeriod.EndDate > today ? today : currentPeriod.EndDate;

            for (var date = periodStart; date <= periodEnd; date = date.AddDays(1))
            {
                if (!workDays.Contains(date.DayOfWeek))
                    continue;

                var exists = await _db.Attendances.AnyAsync(a => a.EmployeeUuid == employeeUuid && a.WorkDate == date && a.DeletedAt == null);
                if (exists)
                {
                    var existing = await _db.Attendances.FirstOrDefaultAsync(a => a.EmployeeUuid == employeeUuid && a.WorkDate == date && a.DeletedAt == null);
                    if (existing != null)
                    {
                        var checkInLocal = date.ToDateTime(dayStart).AddMinutes(-5);
                        var checkOutLocal = checkInLocal.AddHours(8);
                        existing.CheckIn = ToUtcFromBusinessLocal(checkInLocal);
                        existing.CheckOut = ToUtcFromBusinessLocal(checkOutLocal);
                        existing.HoursWorked = 8.0m;
                        existing.Status = "PERFECT";
                    }
                    continue;
                }

                var newCheckInLocal = date.ToDateTime(dayStart).AddMinutes(-5);
                var newCheckOutLocal = newCheckInLocal.AddHours(8);

                _db.Attendances.Add(new Attendance
                {
                    Uuid = Guid.CreateVersion7(),
                    EmployeeUuid = employeeUuid,
                    WorkDate = date,
                    CheckIn = ToUtcFromBusinessLocal(newCheckInLocal),
                    CheckOut = ToUtcFromBusinessLocal(newCheckOutLocal),
                    HoursWorked = 8.0m,
                    Status = "PERFECT",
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

        private async Task SeedOvertimeHistorical(Guid employeeUuid, int periodCount = 10, int avgHoursPerPeriod = 6)
        {
            var attendanceDates = await _db.Attendances
                .AsNoTracking()
                .Where(a => a.EmployeeUuid == employeeUuid && a.DeletedAt == null && a.CheckIn != null && a.CheckOut != null)
                .OrderByDescending(a => a.WorkDate)
                .Select(a => a.WorkDate)
                .Take(periodCount * 3)
                .ToListAsync();

            if (!attendanceDates.Any())
                return;

            var random = new Random(employeeUuid.GetHashCode());
            var createdCount = 0;
            var approvedCount = 0;
            var rejectedCount = 0;

            for (int i = 0; i < Math.Min(periodCount, attendanceDates.Count); i++)
            {
                var date = attendanceDates[i];
                
                var hoursVariation = random.Next(-2, 3);
                var hours = Math.Max(2, avgHoursPerPeriod + hoursVariation);
                
                var rateType = random.Next(100) < 70 ? OvertimeRateType.Extra15 : OvertimeRateType.Double;

                try
                {
                    await _overtime.RequestOvertime(employeeUuid, date, hours, rateType);
                    createdCount++;
                }
                catch
                {
                    continue;
                }
            }

            var allPending = await _db.OvertimeRequests
                .Where(o => o.EmployeeUuid == employeeUuid && o.Status == EntitiesStatus.Pending && o.DeletedAt == null)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            // Aprobar 65%, rechazar 20%, dejar 15% pendientes
            var toApprove = (int)(allPending.Count * 0.65);
            var toReject = (int)(allPending.Count * 0.20);
            var pendingCount = 0;
            
            for (int i = 0; i < allPending.Count; i++)
            {
                try
                {
                    if (i < toApprove)
                    {
                        var approveHours = Math.Max(2, allPending[i].HoursRequested - random.Next(0, 2));
                        await _overtime.Approve(allPending[i].Uuid, approveHours);
                        approvedCount++;
                    }
                    else if (i < toApprove + toReject)
                    {
                        await _overtime.Reject(allPending[i].Uuid);
                        rejectedCount++;
                    }
                    else
                    {
                        // Dejar pendientes las restantes
                        pendingCount++;
                    }
                }
                catch
                {
                    continue;
                }
            }

            Console.WriteLine($"Horas extra seed para empleado: {createdCount} creadas, {approvedCount} aprobadas, {rejectedCount} rechazadas, {pendingCount} pendientes");
        }

        private async Task SeedOvertimeCurrentPeriodPending(Guid employeeUuid)
        {
            // Obtener el período actual
            var currentPeriod = await _db.PayrollPeriods
                .AsNoTracking()
                .Where(p => p.DeletedAt == null)
                .OrderByDescending(p => p.StartDate)
                .FirstOrDefaultAsync();

            if (currentPeriod == null)
                return;

            // Obtener fechas de asistencia del período actual
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var endDate = currentPeriod.EndDate < today ? currentPeriod.EndDate : today;
            
            var attendanceDates = await _db.Attendances
                .AsNoTracking()
                .Where(a => a.EmployeeUuid == employeeUuid 
                    && a.DeletedAt == null 
                    && a.CheckIn != null 
                    && a.CheckOut != null
                    && a.WorkDate >= currentPeriod.StartDate 
                    && a.WorkDate <= endDate)
                .OrderByDescending(a => a.WorkDate)
                .Select(a => a.WorkDate)
                .Take(5)
                .ToListAsync();

            if (!attendanceDates.Any())
                return;

            var random = new Random(employeeUuid.GetHashCode());
            var requestCount = Math.Min(random.Next(2, 5), attendanceDates.Count);

            for (int i = 0; i < requestCount; i++)
            {
                var date = attendanceDates[i];
                var hours = random.Next(2, 5); // Entre 2 y 4 horas
                var rateType = random.Next(100) < 60 ? OvertimeRateType.Extra15 : OvertimeRateType.Double;

                try
                {
                    await _overtime.RequestOvertime(employeeUuid, date, hours, rateType);
                    Console.WriteLine($"Hora extra PENDIENTE creada para empleado: {date:dd/MM/yyyy}, {hours} hrs, {rateType}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error creando hora extra pendiente: {ex.Message}");
                    continue;
                }
            }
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

            // Solicitud APROBADA (futura - próximas vacaciones, 2 días)
            try
            {
                await _leaveRequest.RequestVacations(employeeUuid, new CreateLeaveRequestDTO
                {
                    LeaveTypeUuid = vacLeaveType.Value,
                    StartDate = DateTime.UtcNow.AddDays(45),
                    EndDate = DateTime.UtcNow.AddDays(46),
                    Reason = "Vacaciones de verano"
                });
            }
            catch (ArgumentException) { /* saldo insuficiente o solapamiento — continuar */ }

            // Solicitud PENDIENTE (futura)
            try
            {
                await _leaveRequest.RequestVacations(employeeUuid, new CreateLeaveRequestDTO
                {
                    LeaveTypeUuid = permisoPagadoType.Value,
                    StartDate = DateTime.UtcNow.AddDays(35),
                    EndDate = DateTime.UtcNow.AddDays(35),
                    Reason = "Cita médica importante"
                });
            }
            catch (ArgumentException) { /* solapamiento — continuar */ }

            // Solicitud RECHAZADA (futura)
            try
            {
                await _leaveRequest.RequestVacations(employeeUuid, new CreateLeaveRequestDTO
                {
                    LeaveTypeUuid = permisoNoPagadoType.Value,
                    StartDate = DateTime.UtcNow.AddDays(55),
                    EndDate = DateTime.UtcNow.AddDays(57),
                    Reason = "Asunto personal"
                });
            }
            catch (ArgumentException) { /* solapamiento — continuar */ }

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

        private async Task AssignFamilyData(Guid personUuid, int validChildren, bool spouseCredit)
        {
            var person = await _db.People.FirstOrDefaultAsync(p => p.Uuid == personUuid);
            if (person is null) return;

            person.ValidChildrenCount = validChildren;
            person.SpouseCredit = spouseCredit;
            person.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        private async Task SeedHistoricalLeaveRequests(Guid employeeUuid)
        {
            var vacLeaveType = await _leaveRequest.GetLeaveTypeUuidByCode("VAC");
            var permisoPagadoType = await _leaveRequest.GetLeaveTypeUuidByCode("PPAG");
            var permisoNoPagadoType = await _leaveRequest.GetLeaveTypeUuidByCode("PNPAG");

            if (!vacLeaveType.HasValue || !permisoPagadoType.HasValue || !permisoNoPagadoType.HasValue)
                return;

            var now = DateTime.UtcNow;

            // Datos históricos variados: vacaciones y permisos en meses pasados
            var historicalRequests = new[]
            {
                // Vacaciones aprobadas hace 10 meses (5 días)
                new { LeaveTypeUuid = vacLeaveType.Value, DaysAgo = 300, Duration = 5, Reason = "Vacaciones familiares", Status = EntitiesStatus.Approved },
                // Vacaciones aprobadas hace 6 meses (3 días)
                new { LeaveTypeUuid = vacLeaveType.Value, DaysAgo = 180, Duration = 3, Reason = "Descanso personal", Status = EntitiesStatus.Approved },
                // Vacaciones aprobadas hace 3 meses (2 días)
                new { LeaveTypeUuid = vacLeaveType.Value, DaysAgo = 90, Duration = 2, Reason = "Viaje corto", Status = EntitiesStatus.Approved },
                // Permiso pagado aprobado hace 5 meses (1 día)
                new { LeaveTypeUuid = permisoPagadoType.Value, DaysAgo = 150, Duration = 1, Reason = "Cita médica", Status = EntitiesStatus.Approved },
                // Permiso pagado aprobado hace 2 meses (1 día)
                new { LeaveTypeUuid = permisoPagadoType.Value, DaysAgo = 60, Duration = 1, Reason = "Trámite legal", Status = EntitiesStatus.Approved },
                // Permiso no pagado aprobado hace 4 meses (2 días)
                new { LeaveTypeUuid = permisoNoPagadoType.Value, DaysAgo = 120, Duration = 2, Reason = "Asunto personal urgente", Status = EntitiesStatus.Approved },
                // Vacaciones rechazadas hace 7 meses
                new { LeaveTypeUuid = vacLeaveType.Value, DaysAgo = 210, Duration = 4, Reason = "Vacaciones denegadas por carga laboral", Status = EntitiesStatus.Rejected },
            };

            foreach (var req in historicalRequests)
            {
                var startDate = now.AddDays(-req.DaysAgo).Date;
                // Ajustar a día laboral (lunes-viernes)
                while (startDate.DayOfWeek == DayOfWeek.Saturday || startDate.DayOfWeek == DayOfWeek.Sunday)
                    startDate = startDate.AddDays(1);

                var endDate = startDate;
                var daysAdded = 1;
                while (daysAdded < req.Duration)
                {
                    endDate = endDate.AddDays(1);
                    if (endDate.DayOfWeek != DayOfWeek.Saturday && endDate.DayOfWeek != DayOfWeek.Sunday)
                        daysAdded++;
                }

                // Verificar solapamiento con solicitudes existentes
                var hasOverlap = await _db.LeaveRequests.AnyAsync(lr =>
                    lr.EmployeeUuid == employeeUuid &&
                    lr.DeletedAt == null &&
                    lr.StartDate <= endDate &&
                    lr.EndDate >= startDate);

                if (hasOverlap)
                    continue;

                // Contar feriados en el rango para no restarlos del saldo
                var holidayCount = await _db.Holidays
                    .AsNoTracking()
                    .Where(h => h.DeletedAt == null &&
                                h.Date >= DateOnly.FromDateTime(startDate) &&
                                h.Date <= DateOnly.FromDateTime(endDate))
                    .CountAsync();

                var effectiveDays = req.Duration - holidayCount;
                if (effectiveDays <= 0)
                    continue;

                var createdAt = startDate.AddDays(-RandomShared.Next(3, 15));

                var leaveRequest = new LeaveRequest
                {
                    Uuid = Guid.CreateVersion7(),
                    EmployeeUuid = employeeUuid,
                    LeaveTypeUuid = req.LeaveTypeUuid,
                    StartDate = startDate,
                    EndDate = endDate,
                    TotalDays = effectiveDays,
                    Reason = req.Reason,
                    Status = req.Status,
                    CreatedAt = createdAt,
                    ApprovedAt = req.Status == EntitiesStatus.Approved ? startDate.AddDays(-RandomShared.Next(1, 3)) : null,
                    ApprovedBy = req.Status == EntitiesStatus.Approved ? "SYSTEM_SEED" : null
                };

                _db.LeaveRequests.Add(leaveRequest);
            }

            await _db.SaveChangesAsync();
        }

        private static readonly Random RandomShared = new(42);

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

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var startYear = today.Year - 2;
            var endDate = today.AddMonths(2);
            var periodNo = 1;

            var currentDate = new DateOnly(startYear, 1, 1);
            
            while (currentDate <= endDate)
            {
                var year = currentDate.Year;
                var month = currentDate.Month;
                
                var period1Start = new DateOnly(year, month, 1);
                var period1End = new DateOnly(year, month, 14);
                var period1Pay = new DateOnly(year, month, 15);

                if (period1End <= endDate)
                {
                    await _payrollPeriod.Create(new CreatePayrollPeriodDTO
                    {
                        CalendarUuid = calendar.Uuid,
                        PeriodNo = periodNo++,
                        StartDate = period1Start,
                        EndDate = period1End,
                        PayDate = period1Pay
                    });
                }

                var daysInMonth = DateTime.DaysInMonth(year, month);
                var period2Start = new DateOnly(year, month, 15);
                var period2End = new DateOnly(year, month, Math.Min(28, daysInMonth));
                var period2Pay = period2End.AddDays(1);

                if (period2End <= endDate)
                {
                    await _payrollPeriod.Create(new CreatePayrollPeriodDTO
                    {
                        CalendarUuid = calendar.Uuid,
                        PeriodNo = periodNo++,
                        StartDate = period2Start,
                        EndDate = period2End,
                        PayDate = period2Pay
                    });
                }

                currentDate = currentDate.AddMonths(1);
            }
        }

        private async Task ExecuteHistoricalPayrolls(Guid companyUuid)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var historicalPeriods = await _db.PayrollPeriods
                .Include(pp => pp.CalendarUu)
                .Where(pp => pp.CalendarUu.CompanyUuid == companyUuid && 
                             pp.EndDate < today && 
                             pp.DeletedAt == null)
                .OrderBy(pp => pp.StartDate)
                .ToListAsync();

            var executedCount = 0;
            var failedCount = 0;

            foreach (var period in historicalPeriods)
            {
                var alreadyExecuted = await _db.PayrollRuns.AnyAsync(pr => 
                    pr.PeriodUuid == period.Uuid && 
                    pr.DeletedAt == null);

                if (!alreadyExecuted)
                {
                    try
                    {
                        var success = await ExecuteHistoricalPayrollWithRealisticDate(period);
                        if (success)
                            executedCount++;
                        else
                            failedCount++;
                    }
                    catch (Exception ex)
                    {
                        failedCount++;
                        Console.WriteLine($"Error ejecutando período {period.PeriodNo} ({period.StartDate}-{period.EndDate}): {ex.Message}");
                        continue;
                    }
                }
            }

            Console.WriteLine($"Períodos históricos ejecutados: {executedCount}, Fallidos: {failedCount}, Total procesados: {historicalPeriods.Count}");
        }

        private async Task<bool> ExecuteHistoricalPayrollWithRealisticDate(PayrollPeriod period)
        {
            var employees = await _db.Employees
                .Include(e => e.PersonUu)
                .Where(e =>
                    e.Status == EntitiesStatus.Active &&
                    e.DeletedAt == null &&
                    e.HireDate <= period.EndDate &&
                    e.PersonUu.Email != "admin@kaiconstrucciones.cr")
                .ToListAsync();

            if (!employees.Any())
                return false;

            var success = await _payroll.ExecutePayroll(period.Uuid, enforceCurrentPeriodOnly: false);
            
            if (!success)
                return false;

            var executionDate = period.PayDate.ToDateTime(new TimeOnly(9, 0));

            var run = await _db.PayrollRuns
                .FirstOrDefaultAsync(r => r.PeriodUuid == period.Uuid && r.DeletedAt == null);

            if (run != null)
            {
                run.ExecutedAt = executionDate;
                run.CreatedAt = executionDate;
                
                var payslips = await _db.Payslips
                    .Where(p => p.PayrollRunUuid == run.Uuid)
                    .ToListAsync();

                foreach (var payslip in payslips)
                {
                    payslip.CreatedAt = executionDate;
                }

                var period2 = await _db.PayrollPeriods.FindAsync(period.Uuid);
                if (period2 != null)
                {
                    period2.UpdatedAt = executionDate;
                }

                await _db.SaveChangesAsync();
            }

            return true;
        }

        private async Task SeedCollaboratorBonuses(IEnumerable<Guid> employeeUuids)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            foreach (var employeeUuid in employeeUuids)
            {
                var recentPayslips = await _db.Payslips
                    .AsNoTracking()
                    .Where(p => p.EmployeeUuid == employeeUuid && p.DeletedAt == null)
                    .Where(p => p.PayrollRunUu != null && p.PayrollRunUu.PeriodUu != null)
                    .Where(p => p.PayrollRunUu.PeriodUu.EndDate >= today)
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(2)
                    .ToListAsync();

                if (!recentPayslips.Any())
                    continue;

                await _payslip.AddManualBonusAsync(recentPayslips[0].Uuid, 35000m, 1);

                if (recentPayslips.Count > 1)
                    await _payslip.AddManualBonusAsync(recentPayslips[1].Uuid, 20000m, 1);
            }
        }

        private static DateTime ToUtcFromBusinessLocal(DateTime localDateTime)
        {
            var unspecifiedLocal = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
            return TimeZoneInfo.ConvertTimeToUtc(unspecifiedLocal, BusinessTimeZone);
        }

        private static TimeZoneInfo ResolveBusinessTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Central America Standard Time");
            }
            catch
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");
                }
                catch
                {
                    return TimeZoneInfo.Utc;
                }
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
