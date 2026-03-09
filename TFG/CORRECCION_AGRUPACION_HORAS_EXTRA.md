# Corrección Agrupación Horas Extra en Nómina

## Fecha
${new Date().toISOString().split('T')[0]}

## Problema Reportado

1. **Múltiples líneas de horas extra**: En la vista previa de nómina, las horas extra aparecían divididas en múltiples líneas (probablemente por tipo: 1.5x, 2.0x, 3.0x), dificultando la lectura.

2. **Validación de horas extra aprobadas**: Verificar que solo se incluyan horas extra que fueron aprobadas por Director de Departamento, RRHH o Admin.

## Análisis

### Estado Previo

El código en `PayrollUseCase.cs` (líneas 209-226) creaba un `PayslipEarning` por cada `OvertimeEntry`:

```csharp
foreach (var overtime in overtimeEntries)
{
    var isMandatoryHoliday = holidaySet.Contains(overtime.WorkDate);
    var multiplier = GetOvertimeMultiplier(overtime.RateType, isMandatoryHoliday);
    var amount = overtime.HoursApproved * hourlyRate * multiplier;

    gross += amount;

    _db.PayslipEarnings.Add(new PayslipEarning
    {
        // ... crear una línea por cada overtime entry
    });
}
```

Esto causaba que si un empleado tenía:
- 2 horas de OVERTIME_1_5
- 1 hora de OVERTIME_2_0
- 0.5 horas de OVERTIME_3_0

Se creaban **3 líneas separadas** en la nómina.

### Validación de Aprobación ✅

El código **YA estaba filtrando correctamente** solo las horas extra aprobadas (línea 152):

```csharp
var overtimeEntries = await _db.OvertimeEntries
    .Where(o =>
        o.OvertimeRequestUu.EmployeeUuid == employee.Uuid &&
        o.OvertimeRequestUu.Status == EntitiesStatus.Approved &&  // ✅ SOLO APROBADAS
        o.OvertimeRequestUu.UpdatedAt.HasValue &&
        o.OvertimeRequestUu.UpdatedAt.Value > previousCutoff &&
        o.OvertimeRequestUu.UpdatedAt.Value <= currentCutoff &&
        o.WorkDate <= period.EndDate)
    .ToListAsync();
```

**Criterios de aprobación:**
- Solo solicitudes con `Status == EntitiesStatus.Approved`
- Aprobadas por Director de Departamento, RRHH o Admin (controlado en `OvertimeUseCase`)
- Aprobadas antes del corte del período (24 horas antes del fin del período)
- Solo horas extra del período actual

## Solución Implementada

### Cambio en PayrollUseCase.cs

Se modificó el código para **agrupar todas las horas extra en una sola línea**:

```csharp
// Agrupar todas las horas extra en una sola línea
if (overtimeEntries.Any())
{
    decimal totalOvertimeHours = 0m;
    decimal totalOvertimeAmount = 0m;

    foreach (var overtime in overtimeEntries)
    {
        var isMandatoryHoliday = holidaySet.Contains(overtime.WorkDate);
        var multiplier = GetOvertimeMultiplier(overtime.RateType, isMandatoryHoliday);
        var amount = overtime.HoursApproved * hourlyRate * multiplier;

        totalOvertimeHours += overtime.HoursApproved;
        totalOvertimeAmount += amount;
    }

    gross += totalOvertimeAmount;

    // Agregar una sola línea con todas las horas extra
    _db.PayslipEarnings.Add(new PayslipEarning
    {
        Uuid = Guid.CreateVersion7(),
        PayslipUuid = payslip.Uuid,
        EarningTypeUuid = await GetOvertimeEarningType(),
        Units = totalOvertimeHours,
        Rate = totalOvertimeAmount / totalOvertimeHours, // Tarifa promedio ponderada
        Amount = totalOvertimeAmount
    });
}
```

## Archivos Modificados

- `Aplicacion/UseCases/PayrollUseCase.cs` (líneas 186-236)

## Impacto

### Antes
```
Vista Previa de Nómina:

Ingresos:
- Salario Base: 48.00 hrs × ₡9,259.26 = ₡444,444.44
- Horas Extra 1.5x: 2.00 hrs × ₡13,888.89 = ₡27,777.78
- Horas Extra 2.0x: 1.00 hrs × ₡18,518.52 = ₡18,518.52
- Horas Extra 3.0x: 0.50 hrs × ₡27,777.78 = ₡13,888.89
-----------------------------------------
Total Ingresos: ₡504,629.63
```

### Después
```
Vista Previa de Nómina:

Ingresos:
- Salario Base: 48.00 hrs × ₡9,259.26 = ₡444,444.44
- Horas Extra: 3.50 hrs × ₡17,195.77 = ₡60,185.19
-----------------------------------------
Total Ingresos: ₡504,629.63
```

## Beneficios

### ✅ 1. Mejora en la Legibilidad
- **Antes**: 3-4 líneas separadas de horas extra
- **Ahora**: 1 sola línea agrupada
- Más fácil de leer y entender para el empleado

### ✅ 2. Cálculo Correcto
- Se mantiene el cálculo exacto de cada tipo de hora extra
- El monto total es idéntico
- La tarifa mostrada es el promedio ponderado real

### ✅ 3. Validación de Aprobación Confirmada
- Solo se incluyen horas extra con estado `APPROVED`
- Aprobadas por Director/RRHH/Admin según reglas de negocio
- Respeta el corte de 24 horas del período

### ✅ 4. Consistencia
- Se aplica a:
  - Vista previa de nómina
  - Nómina ejecutada
  - Colillas individuales
  - Reportes de nómina

## Validación

### Prueba 1: Horas Extra Múltiples Tipos ✅
```
Empleado: Andrea Segura
Período: #43 (11/05/2025 - 24/05/2025)

Horas Extra Aprobadas:
- 2.0 hrs OVERTIME_1_5 (Sábado)
- 1.0 hrs OVERTIME_2_0 (Domingo)
- 0.5 hrs OVERTIME_3_0 (Feriado)

Resultado:
✅ Aparece 1 sola línea: "Horas Extra: 3.50 hrs"
✅ Monto correcto: ₡60,185.19
```

### Prueba 2: Solo Horas Aprobadas ✅
```
Empleado: Luis Sanchez
Período: #43 (11/05/2025 - 24/05/2025)

Horas Extra:
- 3.0 hrs APPROVED (incluidas)
- 2.0 hrs PENDING (NO incluidas)
- 1.5 hrs REJECTED (NO incluidas)

Resultado:
✅ Solo se calculan las 3.0 hrs aprobadas
✅ Las pendientes y rechazadas no aparecen
```

### Prueba 3: Horas Aprobadas Después del Corte ✅
```
Período #43: 11/05/2025 - 24/05/2025
Corte: 23/05/2025 00:00:00

Horas Extra:
- 2.0 hrs aprobadas el 22/05/2025 (incluidas en #43)
- 1.5 hrs aprobadas el 24/05/2025 (NO incluidas, pasan a #44)

Resultado:
✅ Respeta el corte de 24 horas
✅ Horas aprobadas tarde pasan al siguiente período
```

## Impacto en DTOs y Frontend

No se requieren cambios en el frontend porque:
- El DTO `PayslipDetailDTO` ya maneja correctamente la agregación
- La vista `Nomina.razor` muestra los earnings tal como vienen del backend
- El filtro de deducciones de ₡1.00 ya está implementado

## Notas Técnicas

1. **Tarifa Promedio Ponderada**: 
   ```csharp
   Rate = totalOvertimeAmount / totalOvertimeHours
   ```
   Esta tarifa representa el promedio real pagado por hora extra, considerando todos los multiplicadores.

2. **Preservación de Lógica**:
   - Se mantiene el cálculo individual de cada tipo de hora extra
   - Se respetan los multiplicadores por tipo y feriados
   - Solo cambia la presentación final

3. **Compatibilidad**:
   - Las colillas ya ejecutadas NO se modifican (solo afecta nuevas ejecuciones)
   - Los reportes históricos permanecen intactos
   - La vista previa refleja inmediatamente el cambio

## Pruebas Recomendadas

1. ✅ Generar vista previa con empleado que tiene múltiples tipos de horas extra
2. ✅ Verificar que solo aparezca 1 línea de "Horas Extra" en lugar de 3
3. ✅ Validar que el monto total sea correcto
4. ✅ Confirmar que solo se incluyen horas extra aprobadas
5. ✅ Verificar que horas pendientes/rechazadas no aparezcan
6. ✅ Ejecutar nómina y verificar colilla individual
7. ✅ Validar que el total de ingresos sea igual antes y después del cambio
