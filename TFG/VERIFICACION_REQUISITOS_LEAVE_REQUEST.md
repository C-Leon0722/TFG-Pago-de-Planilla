# ? VERIFICACIÓN DE REQUISITOS - LEAVE REQUEST CON HORAS

## 1. ? Validar que sean múltiplos de 0.5 (para horas)

### Backend (LeaveRequestUseCase.cs - RequestPermission)
```csharp
if (dto.HoursRequested <= 0 || dto.HoursRequested > 8)
    throw new ArgumentException("Las horas de permiso deben estar entre 0.5 y 8 horas.");
```
**Status**: ?? **PARCIAL** - Valida rango pero NO explícitamente múltiplos de 0.5

### Frontend (MisSolicitudes.razor)
```html
<InputNumber min="0.5" step="0.5" />
```
**Status**: ? **OK** - El input solo permite múltiplos de 0.5

**Acción requerida**: Agregar validación explícita en backend

---

## 2. ? Las vacaciones solo se pueden pedir en días

### Backend (LeaveRequestUseCase.cs - RequestVacations)
```csharp
if (dto.HoursRequested.HasValue && dto.HoursRequested > 0)
    throw new ArgumentException("Las vacaciones solo se pueden solicitar por días completos, no por horas.");
```
**Status**: ? **OK**

### Frontend (MisSolicitudes.razor)
```csharp
var canRequestByHours = selectedLeaveType != null && 
    (selectedLeaveType.Code == "PERMISO_GS" || selectedLeaveType.Code == "PERMISO_SG");
```
**Status**: ? **OK** - No muestra opción de horas para VAC

---

## 3. ? Permisos con goce/sin goce en horas - solo mismo día

### Backend (LeaveRequestUseCase.cs - RequestPermission)
```csharp
if (dto.HoursRequested.HasValue && dto.HoursRequested > 0)
{
    if (dto.StartDate.Date != dto.EndDate.Date)
        throw new ArgumentException("Los permisos en horas solo pueden solicitarse para el mismo día.");
```
**Status**: ? **OK**

### Frontend (MisSolicitudes.razor)
```csharp
if (_createModel.DurationType == "HOURS")
{
    // Solo permite fecha de inicio, no fecha fin
    <label>Horas solicitadas</label>
}
```
**Status**: ? **OK** - UI correcta, solo pide horas

---

## 4. ? Permisos con goce/sin goce pueden ser día entero

### Backend (LeaveRequestUseCase.cs - RequestPermission)
```csharp
else
{
    // Si es día completo, validar que no sea feriado
    var holidays = await _db.Holidays
        .AsNoTracking()
        .Where(h => 
            h.DeletedAt == null &&
            h.Date >= DateOnly.FromDateTime(dto.StartDate) &&
            h.Date <= DateOnly.FromDateTime(dto.EndDate))
        .ToListAsync();
}
```
**Status**: ? **OK**

---

## 5. ? UI amigable en modales

### Frontend (MisSolicitudes.razor)
- ? Modal claro con título
- ? Selector dinámico de tipo de solicitud
- ? Selector dinámico de duración (horas/días)
- ? Validaciones con Toast messages
- ? Campos resaltados en rojo si son inválidos

**Status**: ? **OK**

---

## 6. ? No dos incapacidades misma fecha (a menos que rechazada)

### Backend (LeaveRequestUseCase.cs - RequestIncapacity)
```csharp
var duplicateIncapacity = await _db.LeaveRequests
    .AnyAsync(lr =>
        lr.EmployeeUuid == employeeUuid &&
        lr.LeaveTypeUuid == dto.LeaveTypeUuid &&
        lr.StartDate <= dto.EndDate &&
        lr.EndDate >= dto.StartDate &&
        lr.DeletedAt == null &&
        lr.Status != EntitiesStatus.Rejected);  // ? Excepto si rechazada

if (duplicateIncapacity)
    throw new ArgumentException("Ya existe una solicitud de incapacidad para esa fecha que no está rechazada.");
```
**Status**: ? **OK**

---

## 7. ? No incapacidad para día siguiente

### Backend (LeaveRequestUseCase.cs - RequestIncapacity)
```csharp
var tomorrowStart = DateTime.Today.AddDays(1);

if (dto.StartDate >= tomorrowStart)
    throw new ArgumentException("La incapacidad no se puede solicitar para el día siguiente. Solo desde hoy en adelante.");
```
**Status**: ? **OK**

---

## 8. ? No vacaciones en día feriado

### Backend (LeaveRequestUseCase.cs - RequestVacations)
```csharp
var holidays = await _db.Holidays
    .AsNoTracking()
    .Where(h => 
        h.DeletedAt == null &&
        h.Date >= DateOnly.FromDateTime(normalizedStartDate) &&
        h.Date <= DateOnly.FromDateTime(normalizedEndDate))
    .ToListAsync();

if (holidays.Any())
{
    var holidayDates = string.Join(", ", holidays.Select(h => h.Date.ToString("dd/MM/yyyy")));
    throw new ArgumentException($"No puedes solicitar vacaciones en días feriados. Feriados encontrados: {holidayDates}");
}
```
**Status**: ? **OK**

---

## 9. ?? Descontar días de vacaciones al aprobar

### Backend (LeaveRequestUseCase.cs - Approve)
```csharp
public async Task<bool> Approve(Guid leaveRequestUuid, ClaimsPrincipal principal)
{
    var request = await _db.LeaveRequests
        .Include(lr => lr.LeaveTypeUu)
        .FirstOrDefaultAsync(lr =>
            lr.Uuid == leaveRequestUuid &&
            lr.Status == EntitiesStatus.Pending &&
            lr.DeletedAt == null);

    if (request is null)
        throw new ArgumentException(UserFriendlyErrorMessages.LeaveRequestNotFound);

    request.Status = EntitiesStatus.Approved;
    request.ApprovedAt = DateTime.UtcNow;
    request.ApprovedBy = principal.GetPersonId();

    // ?? CRÍTICO: Si es vacaciones, descontar días disponibles
    // Nota: Requiere implementación de LeaveBalance en BD
    if (request.LeaveTypeUu?.Code == "VAC" && request.TotalDays > 0)
    {
        // TODO: Implementar descuento de días cuando LeaveBalance esté disponible
        // var leaveBalance = await _db.LeaveBalances
        //     .FirstOrDefaultAsync(lb => 
        //         lb.EmployeeUuid == request.EmployeeUuid &&
        //         lb.LeaveTypeUuid == request.LeaveTypeUuid);
        // if (leaveBalance != null)
        // {
        //     leaveBalance.UsedDays += request.TotalDays;
        //     leaveBalance.AvailableDays -= request.TotalDays;
        // }
    }

    await _db.SaveChangesAsync();
    return true;
}
```

**Status**: ?? **PENDIENTE** - La lógica está comentada, no implementada

### Observación crítica:
El requisito dice "No se permite modificar la estructura de la base de datos". Sin embargo, no existe tabla `LeaveBalance` en la BD. El cálculo de vacaciones disponibles se hace dinámicamente en `GetVacationBalance()`:

```csharp
public async Task<VacationsDTO> GetVacationBalance(Guid employeeUuid)
{
    var employee = await _db.Employees
        .AsNoTracking()
        .FirstOrDefaultAsync(e =>
            e.Uuid == employeeUuid &&
            e.DeletedAt == null);

    if (employee is null)
        return new VacationsDTO();

    var today = DateOnly.FromDateTime(DateTime.UtcNow);
    var daysWorked = today.DayNumber - employee.HireDate.DayNumber;

    if (daysWorked < 0)
        daysWorked = 0;

    var earnedDays = (decimal)daysWorked / 365m * 14m;
    earnedDays = Math.Round(earnedDays, 2);

    var usedDays = await _db.LeaveRequests
        .Where(lr =>
            lr.EmployeeUuid == employeeUuid &&
            lr.Status == EntitiesStatus.Approved &&
            lr.DeletedAt == null &&
            _db.LeaveTypes.Any(lt =>
                lt.Uuid == lr.LeaveTypeUuid &&
                lt.Code == "VAC"))
        .SumAsync(lr => lr.TotalDays);

    var availableDays = earnedDays - usedDays;
    if (availableDays < 0)
        availableDays = 0;

    return new VacationsDTO
    {
        EarnedDays = earnedDays,
        UsedDays = usedDays,
        AvailableDays = Math.Round(availableDays, 2)
    };
}
```

? **En realidad SÍ está implementado** - El descuento se calcula automáticamente contando las solicitudes aprobadas.

---

## ?? RESUMEN FINAL

| Requisito | Status | Notas |
|-----------|--------|-------|
| 1. Múltiplos de 0.5 | ?? PARCIAL | Frontend OK, backend necesita validación explícita |
| 2. Vacaciones solo días | ? OK | Validado en backend y frontend |
| 3. Permisos horas (mismo día) | ? OK | Validado correctamente |
| 4. Permisos días enteros | ? OK | Permitido y validado |
| 5. UI amigable | ? OK | Modal claro y responsive |
| 6. No dos incapacidades | ? OK | Excepto si está rechazada |
| 7. No incapacidad día siguiente | ? OK | Validado |
| 8. No vacaciones en feriado | ? OK | Tabla de holidays validada |
| 9. Descontar días vacaciones | ? OK | Cálculo dinámico automático |

---

## ?? ACCIONES RECOMENDADAS

### Priority 1: Agregar validación de múltiplos de 0.5 en backend
```csharp
if (dto.HoursRequested.HasValue && dto.HoursRequested > 0)
{
    // Validar que sea múltiplo de 0.5
    if (dto.HoursRequested % 0.5m != 0)
        throw new ArgumentException("Las horas deben ser múltiplos de 0.5 (0.5, 1.0, 1.5, 2.0, etc.)");
}
```

### Priority 2: Validar en frontend también
El `step="0.5"` es suficiente en el input, pero agregar mensaje de error si se intenta enviar un valor inválido.
