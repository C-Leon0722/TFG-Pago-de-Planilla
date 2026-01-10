using Aplicacion.DTOs;
using Aplicacion.UseCases;
using Dominio.Enums;

namespace Aplicacion.Seeds
{
    public class SystemSeedUseCase
    {
        private readonly LeaveTypeUseCase _leaveType;
        private readonly EarningTypeUseCase _earningType;
        private readonly DeductionTypeUseCase _deductionType;
        private readonly RoleUseCase _role;

        public SystemSeedUseCase(
            LeaveTypeUseCase leaveType,
            EarningTypeUseCase earningType,
            DeductionTypeUseCase deductionType,
            RoleUseCase role)
        {
            _leaveType = leaveType;
            _earningType = earningType;
            _deductionType = deductionType;
            _role = role;
        }

        public async Task SeedAll()
        {
            await SeedEarningTypes();
            await SeedDeductionTypes();
            await SeedRoles();
        }

        private async Task SeedEarningTypes()
        {
            await _earningType.CreateIfNotExists("BASE", "Salario base");
            await _earningType.CreateIfNotExists("OT", "Horas extra");
        }

        private async Task SeedDeductionTypes()
        {
            await _deductionType.CreateIfNotExists(
                code: "CCSS_SEM",
                name: "CCSS – Seguro Enfermedad y Maternidad",
                scope: "EMPLOYEE");

            await _deductionType.CreateIfNotExists(
                code: "CCSS_IVM",
                name: "CCSS – Invalidez, Vejez y Muerte",
                scope: "EMPLOYEE");
        }

        private async Task SeedRoles()
        {
            await _role.CreateIfNotExists("ADMIN", 1);
            await _role.CreateIfNotExists("HR", 2);
            await _role.CreateIfNotExists("EMPLOYEE", 3);
        }
    }
}
