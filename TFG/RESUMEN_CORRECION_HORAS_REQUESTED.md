# Resumen de Correcciones: HoursRequested y Cálculo de Vacaciones

## Problemas Identificados y Resueltos

### 1. ? Error SQL: "Invalid column name 'HoursRequested'"
**Causa:** La propiedad `HoursRequested` estaba definida en la entidad `LeaveRequest` pero NO existe en la base de datos.

**Solución:**
- ? Eliminada propiedad `HoursRequested` de `Dominio\Entidades\LeaveRequest.cs`
- ? Eliminada referencia de `HoursRequested` del DTO `CreateLeaveRequestDTO.cs`
- ? Removida lógica que intentaba usar `HoursRequested` en `LeaveRequestUseCase.cs`
- ? Compilación exitosa

---

### 2. ? Bug de Cálculo de Días de Vacaciones (Frontend)
**Causa:** Uso incorrecto de `DateOnly.DayNumber` que devuelve el número del día en el año (1-365) en lugar de calcular días entre dos fechas.

**Error Original:**
```csharp
var requestedDays = (_createModel.EndDate.Value.DayNumber - _createModel.StartDate.Value.DayNumber) + 1;
```

**Solución Correcta:**
```csharp
var startDate = _createModel.StartDate.Value.ToDateTime(TimeOnly.MinValue);
var endDate = _createModel.EndDate.Value.ToDateTime(TimeOnly.MinValue);
var requestedDays = (endDate - startDate).Days + 1;
```

**Archivo:** `FrontendTFG\Pages\Employee\MisSolicitudes.razor`

---

## Validación del Cálculo de Vacaciones

### Backend (? CORRECTO)
```csharp
private static decimal CalculateDays(DateTime start, DateTime end)
{
    return (decimal)((end.Date - start.Date).TotalDays + 1);
}
```
- Incluye ambos extremos (`+ 1`)
- Se usa en `RequestVacations()` para validar disponibilidad

### Frontend (?? AHORA CORREGIDO)
- Valida disponibilidad de días antes de enviar al servidor
- Usa el mismo cálculo que el backend
- Convertidas fechas `DateOnly` a `DateTime` para la resta

---

## Comportamiento de Solicitudes por Tipo

### VAC (Vacaciones) 
- ? Solo permite seleccionar **POR DÍAS**
- ? Valida disponibilidad contra balance de vacaciones
- ? No permite solicitar en feriados

### INC (Incapacidades)
- ? Solo permite seleccionar **POR DÍAS**
- ? Requiere adjuntar comprobante
- ? No requiere balance de disponibilidad

### PERMISO_GS / PERMISO_SG (Permisos)
- ? Permite seleccionar **POR DÍAS O POR HORAS**
- ? Si es por horas: máximo 8 horas en el mismo día, múltiplos de 0.5
- ? Si es por días: calcula días entre fechas

---

## Cambios en Código

### Archivo: `Dominio\Entidades\LeaveRequest.cs`
```csharp
// ? REMOVIDO
// public decimal? HoursRequested { get; set; }
```

### Archivo: `Aplicacion\DTOs\Employee\LeaveRequested\CreateLeaveRequestDTO.cs`
```csharp
// ? REMOVIDO
// public decimal? HoursRequested { get; set; }
```

### Archivo: `Aplicacion\UseCases\LeaveRequestUseCase.cs`
- ? Removidas validaciones que referenciaban `HoursRequested`
- ? Simplificado `RequestVacations()` y `RequestPermission()`
- ? El cálculo de días sigue siendo correcto

### Archivo: `FrontendTFG\Pages\Employee\MisSolicitudes.razor`
```csharp
// ? ANTES (INCORRECTO)
var requestedDays = (_createModel.EndDate.Value.DayNumber - _createModel.StartDate.Value.DayNumber) + 1;

// ? DESPUÉS (CORRECTO)
var startDate = _createModel.StartDate.Value.ToDateTime(TimeOnly.MinValue);
var endDate = _createModel.EndDate.Value.ToDateTime(TimeOnly.MinValue);
var requestedDays = (endDate - startDate).Days + 1;
```

---

## Estado Final

? **Aplicación compila sin errores**
? **Cálculo de vacaciones es correcto tanto en frontend como en backend**
? **UI muestra selector de horas solo para PERMISOS**
? **Vacaciones e Incapacidades solo trabajan con DÍAS**
? **Sin referencias a columnas inexistentes en BD**

---

## Ejemplos de Cálculo Correcto

| Desde | Hasta | Días Esperados | Cálculo |
|-------|-------|---|---------|
| 01/01 | 01/01 | 1 | (01/01 - 01/01).Days + 1 = 0 + 1 = 1 ? |
| 01/01 | 02/01 | 2 | (02/01 - 01/01).Days + 1 = 1 + 1 = 2 ? |
| 01/01 | 05/01 | 5 | (05/01 - 01/01).Days + 1 = 4 + 1 = 5 ? |

