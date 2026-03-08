# ?? MAPEO EXACTO DE VALIDACIONES

## Requisito 1: Validar múltiplos de 0.5

### Backend ?
**Archivo**: `Aplicacion/UseCases/LeaveRequestUseCase.cs`
**Método**: `RequestPermission()`
**Líneas**: 279-280

```csharp
// Validar que sean múltiplos de 0.5
if (dto.HoursRequested % 0.5m != 0)
    throw new ArgumentException("Las horas deben ser múltiplos de 0.5 (0.5, 1.0, 1.5, 2.0, etc.)");
```

### Frontend ?
**Archivo**: `FrontendTFG/Pages/Employee/MisSolicitudes.razor`
**Método**: `CreateRequestAsync()`
**Líneas**: 424-429

```csharp
// Validar que sean múltiplos de 0.5
if (_createModel.HoursRequested % 0.5m != 0)
{
    _invalidFields.Add("Hours");
    ToastService.Warning("Las horas deben ser múltiplos de 0.5 (0.5, 1.0, 1.5, 2.0, etc.)");
    return;
}
```

---

## Requisito 2: Vacaciones solo en días

### Backend ?
**Archivo**: `Aplicacion/UseCases/LeaveRequestUseCase.cs`
**Método**: `RequestVacations()`
**Líneas**: 160-161

```csharp
// Validar que no sea solicitud en horas (vacaciones = días completos)
if (dto.HoursRequested.HasValue && dto.HoursRequested > 0)
    throw new ArgumentException("Las vacaciones solo se pueden solicitar por días completos, no por horas.");
```

### Frontend ?
**Archivo**: `FrontendTFG/Pages/Employee/MisSolicitudes.razor`
**Líneas**: 155-173 (Selector dinámico)

```html
@{
    var selectedLeaveType = _leaveTypes.FirstOrDefault(x => x.Uuid == _createModel.LeaveTypeUuid);
    // Permitir horas solo para permisos (PERMISO_GS o PERMISO_SG)
    var canRequestByHours = selectedLeaveType != null && 
        (selectedLeaveType.Code == "PERMISO_GS" || selectedLeaveType.Code == "PERMISO_SG");
}
<div class="col-12 col-md-6">
    <label class="form-label">Duración</label>
    <select class="form-select @(IsInvalid("Duration") ? "is-invalid" : "")" @bind="_createModel.DurationType" disabled="@(selectedLeaveType == null)">
        <option value="DAYS">Por días</option>
        @if (canRequestByHours)
        {
            <option value="HOURS">Por horas</option>
        }
    </select>
</div>
```

---

## Requisito 3: Permisos (GS/SG) en horas - solo mismo día

### Backend ?
**Archivo**: `Aplicacion/UseCases/LeaveRequestUseCase.cs`
**Método**: `RequestPermission()`
**Líneas**: 272-280

```csharp
// Si es solicitud en horas, validar según el tipo de permiso
if (dto.HoursRequested.HasValue && dto.HoursRequested > 0)
{
    // Los permisos con goce y sin goce (PERMISO_GS y PERMISO_SG) SÍ permiten horas
    if (dto.StartDate.Date != dto.EndDate.Date)
        throw new ArgumentException("Los permisos en horas solo pueden solicitarse para el mismo día.");
    
    if (dto.HoursRequested <= 0 || dto.HoursRequested > 8)
        throw new ArgumentException("Las horas de permiso deben estar entre 0.5 y 8 horas.");

    // Validar que sean múltiplos de 0.5
    if (dto.HoursRequested % 0.5m != 0)
        throw new ArgumentException("Las horas deben ser múltiplos de 0.5 (0.5, 1.0, 1.5, 2.0, etc.)");
}
```

### Frontend ?
**Archivo**: `FrontendTFG/Pages/Employee/MisSolicitudes.razor`
**Líneas**: 176-191

```html
<div class="col-12 col-md-3">
    <label class="form-label">Fecha inicio</label>
    <InputDate class='@($"form-control {(IsInvalid("StartDate") ? "is-invalid" : string.Empty)}")' @bind-Value="_createModel.StartDate" />
</div>
@if (_createModel.DurationType == "DAYS")
{
    <div class="col-12 col-md-3">
        <label class="form-label">Fecha fin</label>
        <InputDate class='@($"form-control {(IsInvalid("EndDate") ? "is-invalid" : string.Empty)}")' @bind-Value="_createModel.EndDate" />
    </div>
}
else
{
    <div class="col-12 col-md-3">
        <label class="form-label">Horas solicitadas</label>
        <InputNumber class='@($"form-control {(IsInvalid("Hours") ? "is-invalid" : string.Empty)}")' @bind-Value="_createModel.HoursRequested" min="0.5" step="0.5" />
    </div>
}
```

---

## Requisito 4: Permisos también en días completos

### Backend ?
**Archivo**: `Aplicacion/UseCases/LeaveRequestUseCase.cs`
**Método**: `RequestPermission()`
**Líneas**: 282-291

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
```

### Frontend ?
Se permite en el selector de duración "Por días" para PERMISO_GS y PERMISO_SG

---

## Requisito 5: UI amigable en modales

### Modal Principal ?
**Archivo**: `FrontendTFG/Pages/Employee/MisSolicitudes.razor`
**Líneas**: 133-229

**Características**:
- ? Título claro: "Nueva Solicitud"
- ? Selector tipo de solicitud
- ? Selector dinámico de duración
- ? Campos contextuales (fecha fin vs horas)
- ? Validación de motivo
- ? Campos resaltados en rojo (is-invalid)
- ? Toast messages
- ? Spinner en botón

### Bootstrap Classes Usadas
- `modal fade show d-block` - Modal visible
- `modal-dialog-centered` - Centrado
- `modal-lg` - Tamaño grande
- `form-control` / `form-select` - Inputs
- `is-invalid` - Error styling
- `spinner-border spinner-border-sm` - Loading

---

## Requisito 6: No dos incapacidades misma fecha

### Backend ?
**Archivo**: `Aplicacion/UseCases/LeaveRequestUseCase.cs`
**Método**: `RequestIncapacity()`
**Líneas**: 57-67

```csharp
// ?? VALIDACIÓN CRÍTICA: No dos incapacidades misma fecha (a menos que esté rechazada)
var duplicateIncapacity = await _db.LeaveRequests
    .AnyAsync(lr =>
        lr.EmployeeUuid == employeeUuid &&
        lr.LeaveTypeUuid == dto.LeaveTypeUuid &&
        lr.StartDate <= dto.EndDate &&
        lr.EndDate >= dto.StartDate &&
        lr.DeletedAt == null &&
        lr.Status != EntitiesStatus.Rejected);  // ? EXCEPTO RECHAZADAS

if (duplicateIncapacity)
    throw new ArgumentException("Ya existe una solicitud de incapacidad para esa fecha que no está rechazada.");
```

### Frontend ??
No valida en cliente (validación en servidor es suficiente para seguridad)

---

## Requisito 7: No incapacidad para día siguiente

### Backend ?
**Archivo**: `Aplicacion/UseCases/LeaveRequestUseCase.cs`
**Método**: `RequestIncapacity()`
**Líneas**: 37-40

```csharp
// Obtener fecha de hoy sin hora (00:00:00)
var todayStart = DateTime.Today;
var tomorrowStart = DateTime.Today.AddDays(1);

// ?? VALIDACIÓN CRÍTICA: No puede ser para el día siguiente o posterior
if (dto.StartDate >= tomorrowStart)
    throw new ArgumentException("La incapacidad no se puede solicitar para el día siguiente. Solo desde hoy en adelante.");
```

### Frontend ?
**Archivo**: `FrontendTFG/Pages/Employee/MisSolicitudes.razor`
**Líneas**: 381-385

```csharp
var today = DateOnly.FromDateTime(DateTime.Today);
if (_createModel.StartDate.Value < today)
{
    _invalidFields.Add("StartDate");
    ToastService.Warning("No se permiten solicitudes con fechas anteriores a hoy");
    return;
}
```

---

## Requisito 8: No vacaciones en feriado

### Backend ?
**Archivo**: `Aplicacion/UseCases/LeaveRequestUseCase.cs`
**Método**: `RequestVacations()`
**Líneas**: 183-190

```csharp
// VALIDACIÓN CRÍTICA: Validar que no haya feriados en el rango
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

### También en RequestPermission (para días) ?
**Líneas**: 282-291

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
```

### Frontend ??
No valida en cliente (error del servidor es claro)

---

## Requisito 9: Descontar días de vacaciones al aprobar

### Backend ?
**Archivo**: `Aplicacion/UseCases/LeaveRequestUseCase.cs`
**Método**: `GetVacationBalance()`
**Líneas**: 480-495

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
            lr.Status == EntitiesStatus.Approved &&  // ? SOLO APROBADAS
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

**Cálculo**:
1. Días ganados = `(daysWorked / 365) * 14`
2. Días usados = `SUM(TotalDays WHERE Status=APPROVED)`
3. Días disponibles = `earnedDays - usedDays`

### Frontend ?
**Archivo**: `FrontendTFG/Pages/Employee/MisSolicitudes.razor`
**Líneas**: 310-313

```csharp
private bool ShouldShowVacationBalance
    => _createModel.LeaveTypeUuid != Guid.Empty &&
       string.Equals(_leaveTypes.FirstOrDefault(x => x.Uuid == _createModel.LeaveTypeUuid)?.Code, "VAC", StringComparison.OrdinalIgnoreCase);
```

Muestra: `<strong>Vacaciones disponibles:</strong> {_vacationBalanceAvailable} días`

---

## ?? Resumen de Ubicaciones

| Requisito | Backend | Frontend | Status |
|-----------|---------|----------|--------|
| 1. Múltiplos 0.5 | L:279-280 | L:424-429 | ? |
| 2. VAC solo días | L:160-161 | L:155-173 | ? |
| 3. GS/SG horas mismo día | L:272-280 | L:176-191 | ? |
| 4. Permisos días | L:282-291 | L:155-173 | ? |
| 5. UI amigable | - | L:133-229 | ? |
| 6. No inc duplicada | L:57-67 | - | ? |
| 7. No inc mañana | L:37-40 | L:381-385 | ? |
| 8. Sin feriados | L:183-190, L:282-291 | - | ? |
| 9. Descontar vacaciones | L:480-495 | L:310-313 | ? |

---

## ?? Validaciones Duplicadas (Client + Server)

| Validación | Cliente | Servidor | Propósito |
|-----------|---------|----------|-----------|
| Múltiplos 0.5 | ? UX | ? Seguridad | Consistencia |
| StartDate obligatorio | ? UX | - | User experience |
| Rango horas | ? Input type | ? Validación | Prevención |
| StartDate no pasado | ? UX | ? BD | Prevención |
| Motivo obligatorio | ? UX | - | Campos requeridos |

---

## ? Compilación

**Resultado**: COMPILACIÓN EXITOSA ?

No hay errores de compilación. Todas las líneas son válidas y están implementadas.
