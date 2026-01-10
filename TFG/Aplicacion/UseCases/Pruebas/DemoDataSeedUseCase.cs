using Aplicacion.DTOs;
using Aplicacion.UseCases;
using Dominio.Enums;

namespace Aplicacion.Seeds
{
    public class DemoDataSeedUseCase
    {
        private readonly CompanyUseCase _company;
        private readonly PersonUseCase _person;
        private readonly EmployeeUseCase _employee;
        private readonly EmploymentContractUseCase _contract;
        private readonly AttendanceUseCase _attendance;

        public DemoDataSeedUseCase(CompanyUseCase company, PersonUseCase person, EmployeeUseCase employee, EmploymentContractUseCase contract, AttendanceUseCase attendance)
        {
            _company = company;
            _person = person;
            _employee = employee;
            _contract = contract;
            _attendance = attendance;
        }

        //public async Task SeedDemo()
        //{
        //    var company = await _company.CreateDemoCompany();

        //    var person = await _person.Create(new()
        //    {
        //        NationalId = "123456789",
        //        FirstName = "Juan",
        //        LastName = "Pérez",
        //        Email = "juan.perez@demo.com",
        //        Phone = "88888888"
        //    });

        //    var employee = await _employee.CreateEmployee(new()
        //    {
        //        CompanyUuid = company.Uuid,
        //        PersonUuid = person.Uuid,
        //        HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6)),
        //        Status = EntitiesStatus.Active
        //    });

        //    await _contract.Create(new()
        //    {
        //        EmployeeUuid = employee.Uuid,
        //        SalaryType = "MONTHLY",
        //        BaseSalary = 900000,
        //        PayFrequency = "MONTHLY",
        //        Currency = "CRC",
        //        Status = EntitiesStatus.Active
        //    });

        //    await SeedAttendance(employee.Uuid);
        //}

        //private async Task SeedAttendance(Guid employeeUuid)
        //{
        //    for (int i = 1; i <= 5; i++)
        //    {
        //        await _attendance(new()
        //        {
        //            EmployeeUuid = employeeUuid,
        //            WorkDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-i)),
        //            CheckIn = DateTime.UtcNow.AddDays(-i).AddHours(8),
        //            CheckOut = DateTime.UtcNow.AddDays(-i).AddHours(17),
        //            Source = "DEMO"
        //        });
        //    }
        //}
    }
}
