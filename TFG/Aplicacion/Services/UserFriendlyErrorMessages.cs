namespace Aplicacion.Services
{
    /// <summary>
    /// Servicio para retornar mensajes de error amigables al usuario
    /// </summary>
    public static class UserFriendlyErrorMessages
    {
        // Validaciones
        public static string InvalidEmail => "El formato del correo electrónico no es válido.";
        public static string RequiredField(string fieldName) => $"El campo '{fieldName}' es requerido.";
        public static string InvalidDateFormat => "La fecha ingresada no es válida.";
        public static string FutureDateRequired => "La fecha debe ser en el futuro.";
        public static string PastDateRequired => "La fecha debe ser en el pasado o presente.";
        public static string InvalidPhoneFormat => "El formato del teléfono no es válido.";
        public static string InvalidCedula => "La cédula debe tener entre 9 y 12 dígitos.";
        
        // Empleados
        public static string EmployeeNotFound => "No se encontró el empleado solicitado.";
        public static string EmployeeAlreadyExists => "El empleado ya está registrado en el sistema.";
        public static string EmployeeInactive => "Este empleado está inactivo y no puede ser modificado.";
        public static string EmployeeLiquidated => "Este empleado ha sido liquidado y no puede realizar más actividades.";
        
        // Horarios
        public static string ScheduleInUse(int contractCount) => $"No se puede eliminar este horario porque está siendo usado por {contractCount} contrato(s). Por favor, cambia el horario en los contratos antes de intentar eliminarlo.";
        public static string ScheduleNotFound => "El horario solicitado no existe.";
        public static string InvalidScheduleTime => "La hora de salida debe ser posterior a la hora de entrada.";
        
        // Contratos
        public static string ContractNotFound => "El contrato solicitado no existe.";
        public static string InvalidContractDates => "La fecha de inicio debe ser anterior a la fecha de fin.";
        public static string ContractDateConflict => "Las fechas del contrato entran en conflicto con otro contrato existente.";
        public static string InvalidSalary => "El salario debe estar entre ¢250,000 y ¢2,500,000.";
        
        // Asistencia
        public static string CheckInAlreadyExists => "Ya hiciste check-in hoy. No puedes hacer otro hasta mañana.";
        public static string CheckOutBeforeCheckIn => "Debes hacer check-in antes de hacer check-out.";
        public static string NoEmployeeAssociated => "Tu cuenta no tiene un empleado asociado. Contacta al administrador del sistema.";
        public static string NoActiveContract => "No tienes un contrato activo. Contacta con Recursos Humanos.";
        
        // Solicitudes de Permiso / Vacaciones / Incapacidad
        public static string LeaveRequestNotFound => "La solicitud de permiso no existe.";
        public static string InvalidLeaveDates => "La fecha de inicio debe ser anterior a la fecha de fin.";
        public static string InsufficientLeaveDays => "No tienes suficientes días de permiso disponibles.";
        public static string LeaveRequestAlreadyApproved => "Esta solicitud ya ha sido aprobada y no puede ser modificada.";
        public static string LeaveRequestAlreadyRejected => "Esta solicitud ya ha sido rechazada.";
        public static string IncapacityRequiresAttachment => "La incapacidad requiere al menos un documento adjunto.";
        public static string IncapacityDuplicate => "Ya existe una solicitud de incapacidad para esa fecha.";
        public static string IncapacityNoNextDay => "La incapacidad no se puede solicitar para el día siguiente.";
        public static string VacationsCannotBeInHours => "Las vacaciones solo se pueden solicitar por días completos.";
        public static string PermissionMustBeSameDayIfHours => "Los permisos en horas solo pueden solicitarse para el mismo día.";
        public static string HolidayNotAllowed => "No puedes solicitar vacaciones o permisos en días feriados.";
        
        // Liquidación
        public static string TerminationNotFound => "El registro de liquidación no existe.";
        public static string TerminationDateInvalid => "La fecha de liquidación no puede ser anterior a la fecha de contratación.";
        public static string EmployeeAlreadyLiquidated => "Este empleado ya ha sido liquidado.";
        
        // Autenticación
        public static string InvalidCredentials => "El correo o la contraseña son incorrectos.";
        public static string AccountInactive => "Tu cuenta está inactiva. Contacta con el administrador.";
        public static string SessionExpired => "Tu sesión ha expirado. Por favor, inicia sesión nuevamente.";
        public static string UnauthorizedAccess => "No tienes permiso para realizar esta acción.";
        
        // Horas Extra
        public static string InvalidOvertimeHours => "Las horas extra deben estar entre 0.5 y 4 horas.";
        public static string InvalidRateType => "El tipo de tarifa de horas extra no es válido.";
        public static string OvertimeDateInvalid => "Solo puedes solicitar horas extra desde hace una semana hasta hoy.";
        public static string NoAttendanceForOvertimeDay => "No registras asistencia para ese día. No puedes solicitar horas extra si no trabajaste ese día.";
        public static string NoExtraHoursInAttendance => "Debes completar tu check-in y check-out para poder solicitar horas extra ese día.";
        public static string OvertimeHoursExceedAttendance => "Las horas extra solicitadas no pueden exceder las horas de trabajo del día.";
        public static string OvertimeAlreadyRequested => "Ya existe una solicitud de horas extra pendiente o aprobada para ese día.";
        
        // General
        public static string OperationFailed => "No se pudo completar la operación. Por favor, intenta nuevamente.";
        public static string ServerError => "Ocurrió un error en el servidor. Por favor, intenta más tarde.";
        public static string DataConflict => "Hay conflicto con los datos. Por favor, recarga la página e intenta nuevamente.";
    }
}
