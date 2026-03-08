# ?? ESTADO ACTUAL - DATETIME2 CONVERSION IN PROGRESS

## PROGRESO REALIZADO

? Cambios completados:
1. Actualizado `LeaveRequest.cs` - StartDate/EndDate a DateTime
2. Actualizado `CreateLeaveRequestDTO.cs` - StartDate/EndDate a DateTime  
3. Actualizado `DirectorApprovalItemDTO.cs` - StartDate/EndDate a DateTime
4. Actualizado `DemoDataSeedUseCase.cs` - Cambió a DateTime.UtcNow.AddDays()
5. Actualizado comparaciones en múltiples archivos

## ERRORES RESTANTES: ~40

Todos relacionados con desajustes de tipos DateTime <-> DateOnly

## PROBLEMA RAÍZ

El DTO `CreateLeaveRequestDTO` debería ser DateTime (según cambio), pero en tiempo de compilación se ve como DateOnly.
Esto sugiere que:
1. Hay un archivo duplicado del DTO en FrontendTFG que aún tiene DateOnly
2. O el archivo en Aplicacion está siendo regenerado desde template

## SOLUCIÓN INMEDIATA

### 1. Actualizar `FrontendTFG\DTOs\LeaveRequests\CreateLeaveRequestDTO.cs`

```csharp
public class CreateLeaveRequestDTO
{
    public Guid LeaveTypeUuid { get; set; }
    public DateTime StartDate { get; set; }      // DateTime, NO DateOnly
    public DateTime EndDate { get; set; }        // DateTime, NO DateOnly
    public decimal? HoursRequested { get; set; }
    public string? Reason { get; set; }
}
```

### 2. Cambiar todas las comparaciones en LeaveRequestUseCase para NO usar `.Date` en DateOnly

Reemplazar:
- `dto.StartDate.Date` ? `dto.StartDate` (ya es DateTime)
- `dto.EndDate.Date` ? `dto.EndDate` (ya es DateTime)
- `lr.StartDate.Date` ? `lr.StartDate` (ya es DateTime)
- `lr.EndDate.Date` ? `lr.EndDate` (ya es DateTime)

### 3. Para PayrollPeriod que usa DateOnly

En `PayrollUseCase.cs` línea 196, `period.EndDate` y `period.StartDate` son DateOnly:

```csharp
.Where(lr => lr.StartDate.Date <= DateOnly.FromDateTime(period.EndDate) && 
             lr.EndDate.Date >= DateOnly.FromDateTime(period.StartDate))
```

O mejor aún, cambiar PayrollPeriod a usar DateTime también.

### 4. Para ValidationUseCase

Línea 126: `request.StartDate` es DateOnly (el parámetro).
Convertir a DateTime: `request.StartDate.ToDateTime(TimeOnly.MinValue)`

## ARCHIVOS CON DATOONLY QUE DEBEN ACTUALIZARSE

- FrontendTFG/DTOs/LeaveRequests/ - Todos los DTOs aquí
- Verificar si hay otros lugares que usen DateOnly para fechas de LeaveRequest

## RECOMENDACIÓN FINAL

**Cambiar la estrategia**: En lugar de mezclar DateTime y DateOnly, hacer que TODOS sean DateTime:

1. Cambiar todos los DTOs a DateTime
2. Cambiar validaciones a comparar DateTime con DateTime
3. Cambiar PayrollPeriod a DateTime si es posible
4. Simplificar comparaciones sin usar `.Date`

Esto eliminará el 90% de los problemas de conversión de tipos.

---

**PRÓXIMO PASO**: Ejecutar cambios restantes de forma sistemática usando un enfoque DateTime-only
