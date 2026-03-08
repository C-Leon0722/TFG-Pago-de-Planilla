# ?? ANÁLISIS CRÍTICO - CAMBIO DATETIME2

## PROBLEMA RAÍZ

La entidad `LeaveRequest` fue cambiada a `DateTime` en la BD, pero:
1. El DTO `CreateLeaveRequestDTO` aún tiene `DateOnly` (aunque lo actualicé, parece no se guardó)
2. Los DTOs de respuesta tienen `DateOnly`
3. Las funciones helper (`CalculateDays`, `HasOverlap`) esperan `DateOnly`
4. Hay comparaciones mezcladas en múltiples archivos

## ERRORES ACTUALES: 40+

Todos relacionados con conversión de tipos de fecha.

## SOLUCIÓN - CAMBIOS NECESARIOS

### 1. Actualizar DTO CreateLeaveRequestDTO.cs

```csharp
public class CreateLeaveRequestDTO
{
    public Guid LeaveTypeUuid { get; set; }
    public DateTime StartDate { get; set; }   // DateTime, NO DateOnly
    public DateTime EndDate { get; set; }     // DateTime, NO DateOnly
    public decimal? HoursRequested { get; set; }
    public string? Reason { get; set; }
}
```

### 2. Actualizar CalculateDays signature

```csharp
private decimal CalculateDays(DateTime start, DateTime end)
{
    return (decimal)(end.Date - start.Date).TotalDays;
}
```

### 3. Actualizar HasOverlap signature

```csharp
private async Task<bool> HasOverlap(Guid employeeUuid, DateTime start, DateTime end)
{
    return await _db.LeaveRequests
        .AnyAsync(lr =>
            lr.EmployeeUuid == employeeUuid &&
            lr.StartDate.Date <= end.Date &&
            lr.EndDate.Date >= start.Date &&
            lr.DeletedAt == null &&
            (lr.Status == EntitiesStatus.Pending || lr.Status == EntitiesStatus.Approved));
}
```

### 4. Actualizar todos los DTOs de respuesta

Cambiar todas las propiedades `DateOnly` a `DateTime`:
- `DirectorApprovalItemDTO`
- Cualquier otro DTO que use StartDate/EndDate

### 5. Actualizar DemoDataSeedUseCase.cs líneas 322, 323, 330, 331

Cambiar de:
```csharp
StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))
```

A:
```csharp
StartDate = DateTime.UtcNow.AddDays(10)
```

### 6. Actualizar ValidationUseCase.cs

Línea 117: Cambiar `.DayNumber` (DateOnly) a `.Date` (DateTime)
```csharp
.Sum(lr => (lr.EndDate.Date.Day - lr.StartDate.Date.Day) + 1);
```

Líneas 126: Cambiar comparaciones
```csharp
&& !(lr.EndDate.Date < request.StartDate || lr.StartDate.Date > request.EndDate))
```

### 7. Actualizar PayrollUseCase.cs línea 196

```csharp
.Where(lr => lr.StartDate.Date <= period.EndDate.Date && 
             lr.EndDate.Date >= period.StartDate.Date)
```

### 8. Actualizar ReportUseCase.cs líneas 54, 196

```csharp
.Where(lr => lr.StartDate.Date <= toDate && lr.EndDate.Date >= fromDate)
.Where(lr => lr.StartDate.Date >= fromDate && lr.EndDate.Date <= toDate)
```

### 9. En LeaveRequestUseCase.cs - Actualizar todas las asignaciones DTOs

Cambiar de:
```csharp
StartDate = lr.StartDate,  // DateTime a DateOnly ERROR
```

A:
```csharp
StartDate = lr.StartDate,  // Ya es DateTime, OK
```

Los DTOs que reciben estos valores deben ser `DateTime`, no `DateOnly`.

## ARCHIVOS A MODIFICAR (ORDEN PRIORITARIO)

1. ? `Dominio/Entidades/LeaveRequest.cs` - YA HECHO (StartDate/EndDate son DateTime)
2. ? `Aplicacion/DTOs/Employee/LeaveRequested/CreateLeaveRequestDTO.cs` - PENDIENTE
3. ? `Todos los DTOs de respuesta` - PENDIENTE
4. ? `Aplicacion/UseCases/LeaveRequestUseCase.cs` - PARCIALMENTE HECHO
5. ? `Aplicacion/UseCases/DemoDataSeedUseCase.cs` - PENDIENTE
6. ? `Aplicacion/UseCases/ValidationUseCase.cs` - PENDIENTE
7. ? `Aplicacion/UseCases/PayrollUseCase.cs` - PENDIENTE
8. ? `Aplicacion/UseCases/ReportUseCase.cs` - PENDIENTE

## TIEMPO ESTIMADO

30-40 minutos para todos los cambios + compilación

---

**NEXT STEP**: Proceder con cambios en orden
