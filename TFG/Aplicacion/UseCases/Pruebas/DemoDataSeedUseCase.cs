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

        public DemoDataSeedUseCase(
            TFGContext db,
            SystemSeedUseCase systemSeed,
            CompanyUseCase company,
            PersonUseCase person,
            EmployeeUseCase employee,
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
            PayrollUseCase payrollUseCase)
        {
            _db = db;
            _systemSeed = systemSeed;
            _company = company;
            _person = person;
            _employee = employee;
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
        }

        public async Task SeedDemo()
        {
            var suffix = DateTime.UtcNow.ToString("yyyyMMddHHmmss");

            var company = _db.Companies.Where(n => n.Name == "KAI Construcciones").FirstOrDefault();

            if(company == null)
            {
                company = await _company.CreateCompany(new()
                {
                    Name = $"Demo Company S.A. {suffix}",
                    LegalId = $"JUR-{suffix}",
                    CountryCode = "CR",
                    Status = EntitiesStatus.Active
                });
            }
            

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

            var diurna = await _workSchedule.GetByName("Jornada Diurna");
            var mixta = await _workSchedule.GetByName("Jornada Mixta");

            var emp1 = await CreateEmployeeWithContract(company.Uuid, operationsDepartment.Uuid, supervisorPosition.Uuid, "Juan", "Pérez", $"juan.perez.{suffix}@demo.com", "111111111", 10, 520000m, diurna.Uuid);
            var emp2 = await CreateEmployeeWithContract(company.Uuid, operationsDepartment.Uuid, analystPosition.Uuid, "María", "González", $"maria.gonzalez.{suffix}@demo.com", "222222222", 7, 470000m, diurna.Uuid);
            var emp3 = await CreateEmployeeWithContract(company.Uuid, hrDepartment.Uuid, analystPosition.Uuid, "Carlos", "Rojas", $"carlos.rojas.{suffix}@demo.com", "333333333", 5, 610000m, mixta.Uuid);

            await SeedAttendance(emp1.Uuid, diurna.DayStart, missingEvery: 7, incompleteEvery: 6, lateEvery: 3);
            await SeedAttendance(emp2.Uuid, diurna.DayStart, missingEvery: 5, incompleteEvery: 4, lateEvery: 2);
            await SeedAttendance(emp3.Uuid, mixta.DayStart, missingEvery: 6, incompleteEvery: 5, lateEvery: 4);

            await SeedOvertime(emp1.Uuid);
            await SeedOvertime(emp2.Uuid);

            await SeedEmployeeDeductions(emp1.Uuid, salaryReference: 520000m);
            await SeedEmployeeDeductions(emp2.Uuid, salaryReference: 470000m);

            await SeedLeaveRequests(emp1.Uuid);
            await SeedLeaveRequests(emp2.Uuid);

            await SeedHolidays(company.Uuid);
            await SeedPayrollData(company.Uuid);
        }

        public async Task ResetDemoDataKeepingSystemSeedAsync()
        {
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

            await _systemSeed.SeedAll();
        }

        private async Task<Employee> CreateEmployeeWithContract(Guid companyUuid, Guid departmentUuid, Guid jobPositionUuid, string firstName, string lastName, string email, string nationalIdPrefix, int hireMonthsAgo, decimal salary, Guid scheduleUuid)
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

            return employee;
        }

        private async Task SeedAttendance(Guid employeeUuid, TimeOnly dayStart, int missingEvery, int incompleteEvery, int lateEvery)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            for (var i = 1; i <= 730; i++)
            {
                var date = today.AddDays(-i);
                var dayOfWeek = date.DayOfWeek;

                if (dayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                    continue;

                if (i % missingEvery == 0 || i % 2 == 0)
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
            await _overtime.RequestOvertime(employeeUuid, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-6)), 2, OvertimeRateType.Extra15);
            await _overtime.RequestOvertime(employeeUuid, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-3)), 3, OvertimeRateType.Double);

            var pending = await _db.OvertimeRequests
                .Where(o => o.EmployeeUuid == employeeUuid && o.Status == EntitiesStatus.Pending && o.DeletedAt == null)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            if (pending.Count > 0)
                await _overtime.Approve(pending[0].Uuid, 2);

            if (pending.Count > 1)
                await _overtime.Reject(pending[1].Uuid);
        }

        private async Task SeedEmployeeDeductions(Guid employeeUuid, decimal salaryReference)
        {
            var ccssSem = await _deductionType.GetByCode("CCSS_SEM");

            await _employeeDeduction.Create(new()
            {
                EmployeeUuid = employeeUuid,
                DeductionTypeUuid = ccssSem.Uuid,
                Amount = Math.Round(salaryReference * 0.055m, 2),
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-2)),
                EndDate = null,
                Frequency = "BIWEEKLY",
                Status = EntitiesStatus.Active
            });

            await _deductionType.CreateIfNotExists("PCT_5.00", "Asociación solidarista 5%", "EMPLOYEE");
            var pct = await _deductionType.GetByCode("PCT_5.00");

            await _employeeDeduction.Create(new()
            {
                EmployeeUuid = employeeUuid,
                DeductionTypeUuid = pct.Uuid,
                Amount = 1m,
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1)),
                EndDate = null,
                Frequency = "BIWEEKLY",
                Status = EntitiesStatus.Active
            });
        }

        private async Task SeedLeaveRequests(Guid employeeUuid)
        {
            var leaveTypeUuid = await _leaveRequest.GetLeaveTypeUuidByCode("VAC");
            if (!leaveTypeUuid.HasValue)
                return;

            await _leaveRequest.RequestVacations(employeeUuid, new CreateLeaveRequestDTO
            {
                LeaveTypeUuid = leaveTypeUuid.Value,
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(12)),
                Reason = "DEMO-PENDIENTE"
            });

            await _leaveRequest.RequestVacations(employeeUuid, new CreateLeaveRequestDTO
            {
                LeaveTypeUuid = leaveTypeUuid.Value,
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(20)),
                EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(22)),
                Reason = "DEMO-APROBADA"
            });

            var toApprove = await _db.LeaveRequests
                .Where(lr => lr.EmployeeUuid == employeeUuid && lr.Reason == "DEMO-APROBADA" && lr.Status == EntitiesStatus.Pending)
                .OrderByDescending(lr => lr.CreatedAt)
                .FirstOrDefaultAsync();

            if (toApprove is not null)
            {
                toApprove.Status = EntitiesStatus.Approved;
                toApprove.ApprovedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }
        }

        private async Task SeedHolidays(Guid companyUuid)
        {
            var year = DateTime.UtcNow.Year;

            await _holiday.Create(new UpsertHolidayDTO { CompanyUuid = companyUuid, Date = new DateOnly(year, 1, 1), Name = "Año Nuevo", IsMandatory = true });
            await _holiday.Create(new UpsertHolidayDTO { CompanyUuid = companyUuid, Date = new DateOnly(year, 9, 15), Name = "Día de la Independencia", IsMandatory = true });
        }

        private async Task SeedPayrollData(Guid companyUuid)
        {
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

            var start = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-2));
            var periodNo = 1;
            var generatedPeriods = new List<PayrollPeriod>();

            for (var i = 0; i < 48; i++)
            {
                var periodStart = start.AddDays(i * 15);
                var periodEnd = periodStart.AddDays(14);
                var payDate = periodEnd.AddDays(1);

                var period = await _payrollPeriod.Create(new CreatePayrollPeriodDTO
                {
                    CalendarUuid = calendar.Uuid,
                    PeriodNo = periodNo++,
                    StartDate = periodStart,
                    EndDate = periodEnd,
                    PayDate = payDate
                });

                generatedPeriods.Add(period);
            }

            foreach (var period in generatedPeriods.TakeLast(12))
            {
                await _payroll.ExecutePayroll(period.Uuid);
            }
        }
    }
}
