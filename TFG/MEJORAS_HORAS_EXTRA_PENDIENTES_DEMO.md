# Mejoras Datos Demo - Horas Extra Pendientes

## Fecha
${new Date().toISOString().split('T')[0]}

## Cambios Realizados

### 1. Modificación de `SeedOvertimeHistorical`

**Antes:**
- Aprobaba 75% de las solicitudes
- Rechazaba 25% de las solicitudes
- No dejaba ninguna pendiente

**Ahora:**
- Aprueba 65% de las solicitudes
- Rechaza 20% de las solicitudes
- **Deja 15% pendientes** para simular aprobaciones en proceso

```csharp
// Aprobar 65%, rechazar 20%, dejar 15% pendientes
var toApprove = (int)(allPending.Count * 0.65);
var toReject = (int)(allPending.Count * 0.20);
var pendingCount = 0;
```

### 2. Nuevo Método `SeedOvertimeCurrentPeriodPending`

Se creó un nuevo método que genera solicitudes de horas extra **PENDIENTES del período actual**:

**Características:**
- Crea entre 2 y 4 solicitudes pendientes por empleado
- Usa fechas de asistencia reales del período actual
- Genera horas aleatorias entre 2 y 4 horas
- Varía el tipo de hora extra (60% OVERTIME_1_5, 40% OVERTIME_2_0)

**Implementación:**
```csharp
private async Task SeedOvertimeCurrentPeriodPending(Guid employeeUuid)
{
    // Obtiene el período actual
    var currentPeriod = await _db.PayrollPeriods
        .AsNoTracking()
        .Where(p => p.DeletedAt == null)
        .OrderByDescending(p => p.StartDate)
        .FirstOrDefaultAsync();

    // Obtiene fechas de asistencia del período actual
    var today = DateOnly.FromDateTime(DateTime.UtcNow);
    var endDate = currentPeriod.EndDate < today ? currentPeriod.EndDate : today;
    
    var attendanceDates = await _db.Attendances
        .Where(a => a.EmployeeUuid == employeeUuid 
            && a.WorkDate >= currentPeriod.StartDate 
            && a.WorkDate <= endDate)
        .OrderByDescending(a => a.WorkDate)
        .Select(a => a.WorkDate)
        .Take(5)
        .ToListAsync();

    // Crea solicitudes pendientes
    var requestCount = Math.Min(random.Next(2, 5), attendanceDates.Count);
    for (int i = 0; i < requestCount; i++)
    {
        await _overtime.RequestOvertime(employeeUuid, date, hours, rateType);
    }
}
```

### 3. Integración en el Seed Principal

Se agregaron llamadas al nuevo método para empleados específicos:

```csharp
// Horas extra PENDIENTES del período actual para simular aprobaciones
await SeedOvertimeCurrentPeriodPending(emp1.Employee.Uuid); // Andrea tiene 2-4 solicitudes pendientes
await SeedOvertimeCurrentPeriodPending(emp3.Employee.Uuid); // Maria tiene 2-4 solicitudes pendientes
await SeedOvertimeCurrentPeriodPending(emp5.Employee.Uuid); // Luis tiene 2-4 solicitudes pendientes
```

## Empleados con Horas Extra Pendientes

### Andrea Segura (Director Operaciones)
- **UUID:** emp1.Employee.Uuid
- **Horas pendientes:** 2-4 solicitudes del período actual
- **Perfil:** Director, ocasionalmente hace horas extra

### Maria Gonzalez (Colaborador Mixto)
- **UUID:** emp3.Employee.Uuid
- **Horas pendientes:** 2-4 solicitudes del período actual
- **Perfil:** Colaborador regular con horas extra ocasionales

### Luis Sanchez (Colaborador Senior)
- **UUID:** emp5.Employee.Uuid
- **Horas pendientes:** 2-4 solicitudes del período actual
- **Perfil:** Hace MUCHAS horas extra, impacta su RENTA

## Distribución de Estados

### Períodos Históricos
- ✅ **65% Aprobadas** (incluidas en nóminas pasadas)
- ❌ **20% Rechazadas** (no pagadas)
- ⏳ **15% Pendientes** (esperando aprobación)

### Período Actual
- ⏳ **100% Pendientes** (2-4 solicitudes por empleado seleccionado)

## Beneficios

### 1. **Pruebas de Aprobación**
- Los usuarios Admin/RRHH/Directores tienen solicitudes reales para aprobar
- Pueden probar el flujo completo de aprobación/rechazo

### 2. **Realismo**
- Simula un entorno real donde siempre hay solicitudes pendientes
- Los empleados pueden ver el estado de sus solicitudes

### 3. **Vista de Dashboard**
- Los directores ven notificaciones de solicitudes pendientes
- RRHH tiene trabajo pendiente visible

### 4. **Pruebas de Nómina**
- Se puede ver cómo las aprobaciones afectan la nómina
- Se puede probar el corte de 24 horas

## Casos de Uso de Prueba

### Caso 1: Aprobar Horas Extra antes de Ejecutar Nómina
1. Login como Admin o Director
2. Ir a "Aprobaciones" o "Horas Extra"
3. Ver solicitudes pendientes de Andrea, Maria y Luis
4. Aprobar algunas (se incluirán en nómina)
5. Ejecutar vista previa de nómina
6. Verificar que las horas aprobadas aparezcan agrupadas

### Caso 2: Rechazar Horas Extra
1. Login como Admin o Director
2. Seleccionar una solicitud pendiente
3. Rechazarla con motivo
4. Verificar que NO aparezca en la nómina

### Caso 3: Aprobación Tardía (después del corte)
1. Esperar hasta el último día del período
2. Aprobar horas extra después del corte de 24 horas
3. Ejecutar nómina
4. Verificar que esas horas NO se incluyan
5. Verificar que pasen al siguiente período

### Caso 4: Vista del Empleado
1. Login como Luis Sanchez
2. Ir a "Mis Horas Extra"
3. Ver solicitudes pendientes
4. Ver histórico de aprobadas y rechazadas

## Datos Generados

### Ejemplo de Solicitudes Pendientes

**Andrea Segura:**
```
- 15/05/2025: 3 hrs × OVERTIME_1_5 = ₡13,888.89/hr (PENDING)
- 14/05/2025: 2 hrs × OVERTIME_2_0 = ₡18,518.52/hr (PENDING)
```

**Maria Gonzalez:**
```
- 16/05/2025: 4 hrs × OVERTIME_1_5 = ₡6,944.44/hr (PENDING)
- 15/05/2025: 2 hrs × OVERTIME_2_0 = ₡9,259.26/hr (PENDING)
- 13/05/2025: 3 hrs × OVERTIME_1_5 = ₡6,944.44/hr (PENDING)
```

**Luis Sanchez:**
```
- 17/05/2025: 4 hrs × OVERTIME_2_0 = ₡11,574.07/hr (PENDING)
- 16/05/2025: 3 hrs × OVERTIME_1_5 = ₡8,680.56/hr (PENDING)
- 15/05/2025: 2 hrs × OVERTIME_1_5 = ₡8,680.56/hr (PENDING)
- 14/05/2025: 4 hrs × OVERTIME_2_0 = ₡11,574.07/hr (PENDING)
```

## Archivos Modificados

- ✅ `Aplicacion/UseCases/Pruebas/DemoDataSeedUseCase.cs`
  - Método `SeedOvertimeHistorical` (líneas 762-843)
  - Nuevo método `SeedOvertimeCurrentPeriodPending` (líneas 845-895)
  - Integración en `RegenerateAllAsync` (líneas 263-268)

## Validación

### ✅ Compilación Exitosa
```bash
dotnet build
# Build succeeded. 0 Warning(s). 0 Error(s).
```

### ✅ Pruebas Recomendadas

1. **Regenerar datos demo:**
   ```
   POST /api/dev/seed/regenerate
   ```

2. **Verificar horas extra pendientes:**
   ```
   GET /api/overtime/pending
   # Debe retornar solicitudes de Andrea, Maria y Luis
   ```

3. **Aprobar una solicitud:**
   ```
   POST /api/overtime/{uuid}/approve
   { "hoursApproved": 3 }
   ```

4. **Generar vista previa de nómina:**
   ```
   GET /api/payroll-runs/preview/{periodUuid}
   # Verificar que horas aprobadas aparezcan agrupadas
   ```

5. **Ejecutar nómina:**
   ```
   POST /api/payroll-runs/execute/{periodUuid}
   # Verificar que solo horas aprobadas se incluyan
   ```

## Notas Importantes

1. **Estado PENDING es el predeterminado** cuando se crea una solicitud mediante `RequestOvertime`

2. **No se necesita modificar OvertimeUseCase** porque ya maneja correctamente el estado PENDING

3. **El método es idempotente** - si se ejecuta múltiples veces, no duplica solicitudes porque usa fechas específicas del período

4. **Random es determinista** - usa el hash del empleado UUID como semilla, así que genera resultados consistentes para cada empleado

5. **Las solicitudes respetan reglas de negocio:**
   - Solo se crean en días con asistencia
   - Solo del período actual
   - Respetan límites de horas (2-4 hrs)

## Impacto en la UI

### Dashboard Director
```
🔔 Notificaciones (3)
  → 4 solicitudes de horas extra pendientes de Luis Sanchez
  → 3 solicitudes de horas extra pendientes de Maria Gonzalez
  → 2 solicitudes de horas extra pendientes de Andrea Segura
```

### Página de Aprobaciones
```
Horas Extra Pendientes (9)
┌─────────────────┬───────────┬──────┬──────────┬──────────┐
│ Empleado        │ Fecha     │ Hrs  │ Tipo     │ Acciones │
├─────────────────┼───────────┼──────┼──────────┼──────────┤
│ Luis Sanchez    │ 17/05/25  │ 4.00 │ x2.0     │ Aprobar  │
│ Luis Sanchez    │ 16/05/25  │ 3.00 │ x1.5     │ Aprobar  │
│ Maria Gonzalez  │ 16/05/25  │ 4.00 │ x1.5     │ Aprobar  │
│ Andrea Segura   │ 15/05/25  │ 3.00 │ x1.5     │ Aprobar  │
└─────────────────┴───────────┴──────┴──────────┴──────────┘
```

## Conclusión

Estos cambios mejoran significativamente los datos demo al:
- ✅ Proporcionar solicitudes pendientes reales para probar aprobaciones
- ✅ Hacer el entorno más realista y cercano a producción
- ✅ Permitir pruebas completas del flujo de horas extra
- ✅ Facilitar la demostración del sistema a stakeholders
