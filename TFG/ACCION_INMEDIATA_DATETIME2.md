# ?? ACCIÓN INMEDIATA - CAMBIO A DATETIME2

## ?? PROBLEMA CRÍTICO

La BD cambió de `DateOnly` a `DateTime2`, pero el código aún mezcla ambos tipos. Esto causa **30+ errores de compilación**.

## ? SOLUCIÓN - PASOS ORDENADOS

### PASO 1: Actualizar TODOS los DTOs a DateTime

**Archivos a cambiar:**
- `CreateLeaveRequestDTO.cs` - Cambiar StartDate/EndDate a DateTime ? (PARCIAL)
- `CreateLeaveRequestIncapacityDTO.cs` - Cambiar a DateTime
- `Todos los DTOs de LeaveRequest` que tengan fechas

### PASO 2: Actualizar funciones helper en LeaveRequestUseCase

```csharp
// Cambiar firma de:
private decimal CalculateDays(DateOnly start, DateOnly end)

// A:
private decimal CalculateDays(DateTime start, DateTime end)
{
    return (decimal)(end.Date - start.Date).TotalDays;
}

// Cambiar firma de:
private async Task<bool> HasOverlap(Guid employeeUuid, DateOnly start, DateOnly end)

// A:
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

### PASO 3: Actualizar ReportUseCase.cs

Cambiar las comparaciones para usar `.Date` en DateTime:
```csharp
.Where(lr => lr.StartDate.Date <= toDate && lr.EndDate.Date >= fromDate)
.Where(lr => lr.StartDate.Date >= fromDate && lr.EndDate.Date <= toDate)
```

### PASO 4: Actualizar DTOs que retornan LeaveRequest

Todos los DTOs que tengan StartDate/EndDate como `DateOnly` deben cambiar a `DateTime`:
- `DirectorApprovalItemDTO`
- Otros DTOs de respuesta

## ?? CHECKLIST

- [ ] Cambiar CreateLeaveRequestDTO.cs StartDate/EndDate a DateTime
- [ ] Cambiar CreateLeaveRequestIncapacityDTO.cs a DateTime
- [ ] Buscar TODOS los DTOs con DateOnly y cambiar a DateTime
- [ ] Actualizar CalculateDays() signature  
- [ ] Actualizar HasOverlap() signature
- [ ] Actualizar comparaciones en LeaveRequestUseCase.cs (usar .Date)
- [ ] Actualizar comparaciones en ReportUseCase.cs
- [ ] Compilar y verificar 0 errores
- [ ] Pruebas de validación

## ?? VALIDACIONES QUE DEBEN FUNCIONAR

1. **Incapacidad**: No día siguiente, no duplicadas, requiere archivo
2. **Vacaciones**: Solo días, no feriados, valida disponibilidad
3. **Permisos**: Horas (mismo día) o días completos, no feriados

## ? TIEMPO ESTIMADO

15-20 minutos para todos los cambios + compilación

---

**IMPORTANTE**: Todos los cambios deben ser DateTime, NO mezclar con DateOnly
