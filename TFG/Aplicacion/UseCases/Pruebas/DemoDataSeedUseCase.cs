using Aplicacion.DTOs;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;

namespace Aplicacion.Pruebas
{
    public class DemoDataSeedUseCase
    {
        private readonly CompanyUseCase _company;
        private readonly PersonUseCase _person;
        private readonly EmployeeUseCase _employee;
        private readonly EmploymentContractUseCase _contract;
        private readonly AttendanceUseCase _attendance;
        private readonly WorkScheduleUseCase _workSchedule;
        private readonly OvertimeUseCase _overtime;
        private readonly EmployeeDeductionUseCase _employeeDeduction;
        private readonly DeductionTypeUseCase _deductionType;
        private readonly LeaveRequestUseCase _leaveRequest;
        private readonly HolidayUseCase _holiday;
        private readonly DepartmentUseCase _department;
        private readonly JobPositionUseCase _jobPosition;

        public DemoDataSeedUseCase(CompanyUseCase company, PersonUseCase person, EmployeeUseCase employee, EmploymentContractUseCase contract, AttendanceUseCase attendance, 
            WorkScheduleUseCase workScheduleUseCase, OvertimeUseCase overtimeUseCase, EmployeeDeductionUseCase employeeDeductionUseCase, DeductionTypeUseCase deductionType, 
            LeaveRequestUseCase leaveRequest, HolidayUseCase holidayUseCase, DepartmentUseCase departmentUseCase, JobPositionUseCase jobPositionUseCase)
        {
            _company = company;
            _person = person;
            _employee = employee;
            _contract = contract;
            _attendance = attendance;
            _workSchedule = workScheduleUseCase;
            _overtime = overtimeUseCase;
            _employeeDeduction = employeeDeductionUseCase;
            _deductionType = deductionType;
            _leaveRequest = leaveRequest;
            _holiday = holidayUseCase;
            _department = departmentUseCase;
            _jobPosition = jobPositionUseCase;
        }


        public async Task SeedDemo()
        {
            var company = await _company.CreateCompany(new()
            {
                Name = "Demo Company S.A.",
                LegalId = "JURIDICAL_ID",
                CountryCode = "CR",
                Status = EntitiesStatus.Active
            });


            var person = await _person.CreatePerson(new()
            {
                NationalId = "123456789",
                FirstName = "Juan",
                LastName = "Pérez",
                Email = "juan.perez@demo.com",
                Phone = "88888888"
            });


            var employee = await _employee.CreateEmployee(new()
            {
                CompanyUuid = company.Uuid,
                PersonUuid = person.Uuid,
                HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6)),
                Status = EntitiesStatus.Active
            });

            var workSchedule = await _workSchedule.GetByName("Jornada Diurna");

            var contract = await _contract.Create(new()
            {
                EmployeeUuid = employee.Uuid,
                SalaryType = "MONTHLY",
                BaseSalary = 450000m,
                PayFrequency = "MONTHLY",
                Currency = "CRC",
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6)),
                EndDate = null,
                WorkScheduleUuid = workSchedule.Uuid
            });

            await SeedAttendance(employee.Uuid);


            await _overtime.RequestOvertime(
                employee.Uuid,
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-3)),
                4,
                OvertimeRateType.Extra15);

            var ccssSem = await _deductionType.GetByCode("CCSS_SEM");

            await _employeeDeduction.Create(new()
            {
                EmployeeUuid = employee.Uuid,
                DeductionTypeUuid = ccssSem.Uuid,
                Amount = Math.Round(contract.BaseSalary * 0.055m, 2),
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1)),
                EndDate = null,
                Frequency = "MONTHLY",
                Status = EntitiesStatus.Active
            });


            var leaveTypeUuid = await _leaveRequest.GetLeaveTypeUuidByCode("VAC");

            if (leaveTypeUuid.HasValue)
            {
                await _leaveRequest.RequestVacations(employee.Uuid, new()
                {
                    LeaveTypeUuid = leaveTypeUuid.Value,
                    StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                    EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14)),
                    Reason = "Vacaciones de prueba"
                });
            }

            await _holiday.Create(new()
            {
                CompanyUuid = company.Uuid,
                Date = new DateOnly(DateTime.UtcNow.Year, 1, 1),
                Name = "Año Nuevo",
                IsMandatory = true
            });

            var department = await _department.CreateDepartment(new()
            {
                CompanyUuid = company.Uuid,
                Name = "Cuadrilla",
                Status = EntitiesStatus.Active
            });

            var jobPosition = await _jobPosition.CreateJobPosition(new()
            {
                CompanyUuid = company.Uuid,
                Name = "Supervisor",
                Status = EntitiesStatus.Active
            });
        }

        private async Task SeedAttendance(Guid employeeUuid)
        {
            for (int i = 1; i <= 5; i++)
            {
                await _attendance.CheckIn(employeeUuid, "DEMO");
            }
        }
    }
}
