# ? PLAN VIABLE: IMPLEMENTACIÓN SIN MODIFICAR BD

Después de analizar el código, **SÍ ES VIABLE** implementar TODO sin modificar BD. Aquí está cómo:

---

## 1. DEDUCCIONES PORCENTUALES ?

### Análisis de la BD actual:

**Estado actual:**
```csharp
EmployeeDeduction
?? Amount: decimal (monto fijo)
?? Frecuencia se controla por campo `Frequency`

DeductionType
?? Code: "CCSS_SEM", "CCSS_IVM", "CAJA", etc.
?? Scope: "EMPLOYEE" o "COMPANY"
```

**Las deducciones estatutarias SÍ son porcentuales** (están hardcodeadas):
```csharp
private static readonly Dictionary<string, decimal> StatutoryRates = new()
{
    { "CCSS_SEM", 0.055m },   // 5.5%
    { "CCSS_IVM", 0.0417m }   // 4.17%
};
```

### ? SOLUCIÓN VIABLE: Usar `DeductionType.Code` como identificador

**Patrón propuesto:**
```
Si el Code comienza con "PERCENT_":
  ?? Ej: "PERCENT_5.5" = Deducción del 5.5% del salario
  ?? El porcentaje se extrae del nombre del Code
  ?? Ej: "PERCENT_10" = 10% del salario

Si el Code NO comienza con "PERCENT_":
  ?? Es una deducción FIJA = se toma EmployeeDeduction.Amount
```

**Ventajas:**
- ? NO modifica BD
- ? Compatible con deducciones existentes
- ? Flexible: Admin puede crear "PERCENT_2.5" sin cambiar código
- ? Similar a cómo ya funciona con CCSS

**Implementación en PayrollUseCase:**

```csharp
private async Task<decimal> ApplyEmployeeDeductions(
    Guid payslipUuid, 
    Guid employeeUuid, 
    PayrollPeriod period,
    decimal grossEarnings)
{
    decimal total = 0;

    var deductions = await _db.EmployeeDeductions
        .Include(ed => ed.DeductionTypeUu)  // Incluir el tipo
        .Where(ed =>
            ed.EmployeeUuid == employeeUuid &&
            ed.Status == EntitiesStatus.Active &&
            ed.DeletedAt == null &&
            ed.StartDate <= period.EndDate &&
            (ed.EndDate == null || ed.EndDate >= period.StartDate))
        .ToListAsync();

    foreach (var deduction in deductions)
    {
        decimal deductionAmount = 0;

        // NUEVA LÓGICA: Detectar si es porcentual
        if (deduction.DeductionTypeUu?.Code?.StartsWith("PERCENT_") == true)
        {
            // Es porcentual: Extraer el número del código
            var percentageStr = deduction.DeductionTypeUu.Code.Replace("PERCENT_", "");
            if (decimal.TryParse(percentageStr, out var percentage))
            {
                deductionAmount = Math.Round(grossEarnings * (percentage / 100), 2);
            }
        }
        else
        {
            // Es fijo: Usar Amount directamente
            deductionAmount = deduction.Amount;
        }

        total += deductionAmount;

        _db.PayslipDeductions.Add(new PayslipDeduction
        {
            Uuid = Guid.CreateVersion7(),
            PayslipUuid = payslipUuid,
            DeductionTypeUuid = deduction.DeductionTypeUuid,
            Amount = deductionAmount
        });
    }

    return total;
}
```

---

## 2. HORAS EXTRAS ?

### Estado actual:

**Tablas existentes:**
- `OvertimeRequest` ? Solicitud del colaborador ?
- `OvertimeEntry` ? Aprobación del director ?

**En PayrollUseCase:**
- Ya se buscan y calculan automáticamente ?
- Se crea `PayslipEarning` con el cálculo ?

### ? SOLUCIÓN: Solo hacer interfaz de usuario

**Página `/horas-extras.razor`:**
1. **Para colaborador:**
   - Ver mis solicitudes
   - Modal para nueva solicitud
   - Cancelar solicitud pendiente

2. **Para director:**
   - Ver solicitudes pendientes
   - Aprobar (crea `OvertimeEntry`)
   - Rechazar (borra `OvertimeRequest`)

3. **Cálculo automático:** Ya funciona en `PayrollUseCase`

**NO hay cambios en BD, solo frontend puro.**

---

## 3. CONTRATO DE EMPLEADO ?

### Estado actual:

```csharp
EmploymentContract
?? StartDate: DateOnly      ? CLAVE!
?? EndDate: DateOnly?       ? CLAVE!
?? BaseSalary: decimal
?? PayFrequency: string
?? Status: string ("Active", "Inactive")
?? CreatedAt, UpdatedAt
```

**Cómo se selecciona en PayrollUseCase:**
```csharp
var contract = await _db.EmploymentContracts
    .Where(c =>
        c.EmployeeUuid == employee.Uuid &&
        c.Status == EntitiesStatus.Active &&      // ? Status
        c.DeletedAt == null)
    .OrderByDescending(c => c.StartDate)          // ? Última versión
    .FirstOrDefaultAsync();
```

### ? SOLUCIÓN: CRUD de contratos sin BD

**Flujo:**
1. Cuando cambias salario ? se actualiza el contrato actual
2. **O**: Crear nuevo contrato con `StartDate` = hoy y terminar el anterior
3. El sistema siempre usa el `Status = "Active"` y más reciente

**Lógica:**
```csharp
// Opción A: Actualizar el actual
contract.BaseSalary = newSalary;
contract.UpdatedAt = DateTime.UtcNow;

// Opción B: Crear versión nueva (mejor para auditoría)
var newContract = new EmploymentContract
{
    Uuid = Guid.CreateVersion7(),
    EmployeeUuid = employee.Uuid,
    StartDate = DateOnly.FromDateTime(DateTime.Now),
    BaseSalary = newSalary,
    PayFrequency = oldContract.PayFrequency,
    Status = "Active",
    CreatedAt = DateTime.UtcNow
};
var oldContract = contracts.OrderByDescending(c => c.StartDate).First();
oldContract.EndDate = DateOnly.FromDateTime(DateTime.Now.AddDays(-1));
oldContract.Status = "Inactive";
```

---

## 4. BONOS MANUALES ?

### Estado actual:

```csharp
PayslipEarning
?? Units: decimal       // Cantidad (ej: 1)
?? Rate: decimal        // Tarifa (ej: 10000)
?? Amount: decimal      // Total = Units * Rate
?? EarningTypeUuid      // Tipo (BONUS, OVERTIME, etc.)
?? PayslipUuid          // En qué colilla
```

### ? SOLUCIÓN: Crear PayslipEarning directamente

**Cuando admin agrega bono:**
1. Selecciona colilla
2. Elige tipo de ingreso (BONUS, COMMISSION, etc.)
3. Ingresa monto
4. Sistema crea `PayslipEarning`
5. Automáticamente se recalcula en frontend

**No hay cambios en BD. Es solo crear registros.**

---

## 5. HORARIOS DE TRABAJO ?

### Estado actual:

```csharp
WorkSchedule
?? Uuid
?? Code: string
?? StartTime: TimeOnly
?? EndTime: TimeOnly
?? Description: string
?? Status
```

### ? SOLUCIÓN: CRUD puro de WorkSchedule

**Funcionalidad:**
1. Crear horarios (8am-5pm, 6am-3pm, etc.)
2. Listar horarios disponibles
3. Asignar a empleado (vinculado en `EmploymentContract.WorkScheduleUuid`)
4. Editar/eliminar horarios

**Cálculo de horas en asistencia:**
- Si existe `WorkSchedule` ? se usa para validar (opcional)
- Si no existe ? se permite cualquier horario

---

## ?? RESUMEN: VIABILIDAD

```
FEATURE                    MODIFICAR BD?   VIABLE?   COMPLEJIDAD
????????????????????????????????????????????????????????????????
Deducciones Porcentuales       NO            ?         MEDIA
Horas Extras                   NO            ?         BAJA
Contrato Empleado              NO            ?         MEDIA
Bonos Manuales                 NO            ?         BAJA
Horarios Trabajo               NO            ?         BAJA
????????????????????????????????????????????????????????????????
TOTAL                          NO            ?         100% VIABLE
```

---

## ?? PLAN IMPLEMENTACIÓN REALISTA (SIN MODIFICAR BD)

### FASE 1: Deducciones Porcentuales (3-4 días)

**Backend:**
1. Actualizar `PayrollUseCase.ApplyEmployeeDeductions()`
   - Detectar `Code.StartsWith("PERCENT_")`
   - Calcular porcentaje si aplica
   - Si no, usar Amount fijo

2. Tests unitarios

**Frontend:**
1. Componente de deducción mejorado
2. Opción para crear `DeductionType` con "PERCENT_X.X"
3. Validación

**BD:** CERO cambios ?

---

### FASE 2: Horas Extras (3-4 días)

**Frontend:**
1. Página `/horas-extras`
2. Tabla de solicitudes
3. Modal nueva solicitud
4. Tablapendientes (director)
5. Aprobar/rechazar

**Backend:**
- Endpoints ya existen ?
- Lógica ya existe ?

**BD:** CERO cambios ?

---

### FASE 3: Contrato Empleado (3-4 días)

**Frontend:**
1. Página `/empleados/{uuid}/contrato`
2. Ver contrato actual
3. Editar salario
4. Cambiar horario
5. Historial de cambios

**Backend:**
- Endpoints ya existen ?
- Lógica: cuando cambias, actualizar o crear nueva versión

**BD:** CERO cambios ?

---

### FASE 4: Bonos Manuales (2-3 días)

**Frontend:**
1. Modal en página `/nomina`
2. Agregar earning a colilla
3. Seleccionar tipo
4. Ingresar monto
5. Recalcular

**Backend:**
- Endpoints ya existen ?
- Solo crear `PayslipEarning`

**BD:** CERO cambios ?

---

### FASE 5: Horarios Trabajo (2-3 días)

**Frontend:**
1. Página `/horarios`
2. CRUD de horarios
3. Asignar a empleados

**Backend:**
- Endpoints ya existen ?

**BD:** CERO cambios ?

---

## ?? TOTAL ESTIMADO

**Tiempo completo:** 13-20 días (4 semanas) en lugar de 6 semanas  
**Complejidad:** MEDIA (menos risky sin cambios BD)  
**Viabilidad:** 100% ?

---

## ?? PUNTOS CRÍTICOS

### 1. Deducciones Porcentuales
- Usar `DeductionType.Code` como patrón
- Ej: "PERCENT_5.5" = 5.5% del salario

### 2. Contrato Empleado
- Decidir: ¿Actualizar actual o crear nueva versión?
- Si creas nueva versión ? mejor auditoría

### 3. Cálculos de Nómina
- Solo se ejecuta cuando haces `PayrollRun`
- Todo está en `GeneratePayslip()`
- No hay que cambiar esta lógica

### 4. Validaciones
- Frontend: Blazor standard
- Backend: En UseCases ya existen

---

## ?? SIGUIENTE PASO

¿Quieres que comience con la **implementación paso a paso** comenzando por:

1. **Deducciones Porcentuales** (Backend)
   - Actualizar `PayrollUseCase`
   - Tests

2. **O directamente con las páginas:**
   - Horas Extras page
   - Contrato page
   - Etc.

¿Cuál prefieres? Estoy listo para codificar. ??
