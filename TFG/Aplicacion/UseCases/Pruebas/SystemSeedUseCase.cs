using Aplicacion.DTOs;
using Aplicacion.UseCases;
using Dominio.Entidades;
using Dominio.Enums;

namespace Aplicacion.Pruebas
{
    public class SystemSeedUseCase
    {
        private readonly LeaveTypeUseCase _leaveType;
        private readonly EarningTypeUseCase _earningType;
        private readonly DeductionTypeUseCase _deductionType;
        private readonly RoleUseCase _role;
        private readonly WorkScheduleUseCase _workSchedule;

        public SystemSeedUseCase(LeaveTypeUseCase leaveType,EarningTypeUseCase earningType, DeductionTypeUseCase deductionType, RoleUseCase role, WorkScheduleUseCase workSchedule)
        {
            _leaveType = leaveType;
            _earningType = earningType;
            _deductionType = deductionType;
            _role = role;
            _workSchedule = workSchedule;
        }

        public async Task SeedAll()
        {
            await SeedEarningTypes();
            await SeedDeductionTypes();
            await SeedRoles();
            await SeedWorkSchedules();
            await SeedLeaveTypes();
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

        private async Task SeedRoles()
        {
            await _role.CreateIfNotExists("ADMIN", 1);
            await _role.CreateIfNotExists("HR", 2);
            await _role.CreateIfNotExists("EMPLOYEE", 3);
        }

        private async Task SeedLeaveTypes()
        {
            await _leaveType.CreateIfNotExists("VAC", "Vacaciones", true, "PAID");
            await _leaveType.CreateIfNotExists("INC", "Incapacidad", true, "PAID");
            await _leaveType.CreateIfNotExists("MAT", "Licencia por maternidad", true, "PAID");
            await _leaveType.CreateIfNotExists("PAT", "Licencia por paternidad", true, "PAID");
            await _leaveType.CreateIfNotExists("PPAG", "Permiso con goce de salario", true, "PAID");
            await _leaveType.CreateIfNotExists("PNPAG", "Permiso sin goce de salario", false, "UNPAID");
            await _leaveType.CreateIfNotExists("SUSP", "Suspensión disciplinaria", false, "UNPAID");
        }
    }
}
