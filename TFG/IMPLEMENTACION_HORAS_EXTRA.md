# ?? IMPLEMENTACIÓN - HORAS EXTRA (OVERTIME) MEJORADO

## ? CAMBIOS REALIZADOS

### 1. **Permitir solicitudes desde hace hasta 1 semana**
**Archivo:** `Aplicacion/UseCases/OvertimeUseCase.cs`

**Cambio:**
```csharp
// Antes: Solo para hoy y próximas 4 semanas
if (workDate < today || workDate > today.AddDays(28))

// Ahora: Hasta 7 días atrás y hasta hoy
var oneWeekAgo = today.AddDays(-7);
if (workDate < oneWeekAgo || workDate > today)
```

**Beneficio:** Los empleados pueden solicitar horas extra que trabajaron hasta hace una semana.

---

### 2. **Validar que haya asistencia el día solicitado**
**Archivo:** `Aplicacion/UseCases/OvertimeUseCase.cs`

**Validaciones:**
? Debe existir registro de asistencia para ese día
? Debe tener check-in registrado
? Debe tener check-out registrado
? Debe tener horas de trabajo registradas (> 0)

**Código:**
```csharp
var attendance = await _db.Attendances
    .FirstOrDefaultAsync(a =>
        a.EmployeeUuid == employeeUuid &&
        a.WorkDate == workDate &&
        a.DeletedAt == null);

if (attendance is null)
    throw new ArgumentException(UserFriendlyErrorMessages.NoAttendanceForOvertimeDay);

if (attendance.CheckIn is null || attendance.CheckOut is null)
    throw new ArgumentException("No tiene check-out registrado...");

if (!attendance.HoursWorked.HasValue || attendance.HoursWorked <= 0)
    throw new ArgumentException("No hay horas de trabajo registradas...");
```

**Beneficio:** Previene solicitudes de horas extra sin evidencia de asistencia.

---

### 3. **Validar que no exista solicitud duplicada**
**Archivo:** `Aplicacion/UseCases/OvertimeUseCase.cs`

**Validación:**
? No permite dos solicitudes pendientes o aprobadas para el mismo día

**Código:**
```csharp
var hasRequestSameDay = await _db.OvertimeRequests
    .AnyAsync(o =>
        o.EmployeeUuid == employeeUuid &&
        o.RequestDate == workDate &&
        o.DeletedAt == null &&
        (o.Status == EntitiesStatus.Pending || o.Status == EntitiesStatus.Approved));

if (hasRequestSameDay)
    throw new ArgumentException(UserFriendlyErrorMessages.OvertimeAlreadyRequested);
```

---

### 4. **Mensajes de error user-friendly**
**Archivo:** `Aplicacion/Services/UserFriendlyErrorMessages.cs`

**Mensajes agregados:**
```
InvalidOvertimeHours: "Las horas extra deben estar entre 0.5 y 4 horas."
InvalidRateType: "El tipo de tarifa de horas extra no es válido."
OvertimeDateInvalid: "Solo puedes solicitar horas extra desde hace una semana hasta hoy."
NoAttendanceForOvertimeDay: "No registras asistencia para ese día..."
NoExtraHoursInAttendance: "Debes completar tu check-in y check-out..."
OvertimeAlreadyRequested: "Ya existe una solicitud de horas extra pendiente o aprobada para ese día."
```

---

### 5. **Endpoint mejorado con manejo de excepciones**
**Archivo:** `ApiBackend/Endpoints/OvertimeEndpoints.cs`

**Cambios:**
? Try-catch para manejar ArgumentException
? Retorna mensajes específicos al frontend
? Respuestas JSON con estructura: `{ success, message }`

**Código:**
```csharp
try
{
    var success = await app.RequestOvertime(...);
    return success 
        ? Results.Ok(new { success = true, message = "..." })
        : Results.BadRequest(new { success = false, message = "..." });
}
catch (ArgumentException ex)
{
    return Results.BadRequest(new { success = false, message = ex.Message });
}
```

---

### 6. **Frontend mejorado**
**Archivo:** `FrontendTFG/Pages/Employee/HorasExtra.razor`

**Cambios:**
? Validación permite fechas desde hace 7 días
? Muestra mensajes específicos del servidor
? Texto de ayuda actualizado

**Código:**
```csharp
var oneWeekAgo = today.AddDays(-7);
if (_request.WorkDate < oneWeekAgo || _request.WorkDate > today)
{
    ToastService.Warning("Solo puedes solicitar horas extra desde hace una semana hasta hoy.");
    return;
}

// Muestra mensaje del servidor
ToastService.Error(result.ErrorMessage ?? "No se pudo registrar...");
```

---

## ?? COMPARACIÓN ANTES vs DESPUÉS

| Aspecto | Antes | Después |
|---------|-------|---------|
| **Rango de fechas** | Hoy + 28 días | Hace 7 días + hoy |
| **Validación asistencia** | ? No | ? Sí (check-in/out) |
| **Validación horas trabajadas** | ? No | ? Sí (> 0) |
| **Prevención duplicados** | ? Sí | ? Sí (mejorado) |
| **Mensajes error** | Genéricos | Específicos y claros |
| **Manejo excepciones** | ? No | ? Try-catch |

---

## ?? CASOS DE USO

### ? Caso 1: Solicitud válida
**Escenario:**
- Empleado trabajó hace 3 días
- Tiene check-in y check-out registrados
- Completó 8 horas de trabajo
- Solicita 2 horas extra

**Resultado:** ? Solicitud creada exitosamente

---

### ? Caso 2: Sin asistencia
**Escenario:**
- Empleado intenta solicitar horas extra para un día
- No tiene registro de asistencia para ese día

**Resultado:** ? "No registras asistencia para ese día..."

---

### ? Caso 3: Solicitud sin check-out
**Escenario:**
- Empleado tiene check-in pero no check-out

**Resultado:** ? "No tiene check-out registrado para ese día..."

---

### ? Caso 4: Duplicado
**Escenario:**
- Empleado ya tiene una solicitud pendiente para ese día
- Intenta solicitar nuevamente

**Resultado:** ? "Ya existe una solicitud de horas extra pendiente..."

---

### ? Caso 5: Fecha inválida
**Escenario:**
- Intenta solicitar para hace 10 días (más de una semana)
- O intenta para una fecha futura

**Resultado:** ? "Solo puedes solicitar horas extra desde hace una semana hasta hoy."

---

## ?? ARCHIVOS MODIFICADOS

? `Aplicacion/UseCases/OvertimeUseCase.cs` - Lógica de validación
? `Aplicacion/Services/UserFriendlyErrorMessages.cs` - Mensajes amigables
? `ApiBackend/Endpoints/OvertimeEndpoints.cs` - Manejo de excepciones
? `FrontendTFG/Pages/Employee/HorasExtra.razor` - Validación frontend

---

## ? BENEFICIOS

1. **Seguridad:** Previene solicitudes sin evidencia de trabajo
2. **Exactitud:** Valida que el empleado realmente trabajó ese día
3. **Experiencia:** Mensajes claros que explican por qué se rechaza una solicitud
4. **Flexibilidad:** Permite solicitudes retroactivas (hasta 7 días atrás)
5. **Integridad:** Previene solicitudes duplicadas

---

**Estado:** ? COMPLETADO Y COMPILADO EXITOSAMENTE
