# Plan por fases — Auditoría de reglas de negocio de nómina (Costa Rica)

> Objetivo: validar si el sistema calcula correctamente pago por horas, permisos sin goce, deducciones obligatorias del trabajador (CCSS+BPOP como monto único), renta y neto; y detectar `OK / FALTA / RIESGO`.
>
> Restricción operativa: **no modificar base de datos**. Solo sugerencias de BD si son estrictamente necesarias para cumplimiento legal o auditabilidad, incluyendo alternativa sin cambios de BD.

---

## Fase 0 — Alcance, criterios y evidencia

**Estado:** ? COMPLETADA

### Objetivo
Alinear exactamente qué se va a auditar y cómo se calificará.

### Resultado de la fase
Se definió y dejó cerrado el alcance funcional, los criterios de calificación y el formato obligatorio de evidencia para todo el proceso.

### Alcance funcional validado
1. Nómina **quincenal** basada en horas.
2. Valor hora derivado de salario base mensual.
3. Cálculo de:
   - horas ordinarias,
   - horas extra (1.5×),
   - feriado trabajado (2.0×),
   - permisos sin goce.
4. Deducción única trabajador (CCSS+BPOP): **10.83%**.
5. Renta mensual por tramos 2026 + créditos fiscales.
6. Salidas auditables por período: **bruto**, **deducción CCSS/BPOP (única)**, **renta asignada**, **neto**.

### Criterios de calificación (congelados)
- `OK`: implementado, parametrizable cuando aplica y trazable en evidencia.
- `FALTA`: no existe, está incompleto o incumple regla mínima legal/funcional.
- `RIESGO`: existe parcialmente, depende de supuestos frágiles o puede generar desvíos legales/contables.

### Formato de evidencia (obligatorio)
Por cada regla auditada se documentará:
- Ruta de archivo (`file path`), clase y método.
- Fórmula implementada (textual o pseudocódigo fiel).
- Origen de parámetro (config runtime, appsettings, código fijo, etc.).
- Estado (`OK/FALTA/RIESGO`) y justificación breve.

### Matriz base de auditoría (inicial)
| Regla | Estado inicial | Evidencia requerida |
|---|---|---|
| Valor por hora | Pendiente | Método de cálculo + parámetros jornada/salario |
| Permiso sin goce impacta bruto | Pendiente | Flujo de horas pagadas vs horas sin goce |
| Bruto (ordinario+extra+feriado) | Pendiente | Fórmulas por componente y suma |
| Extra 1.5× | Pendiente | Regla explícita y aplicación |
| Feriado 2.0× | Pendiente | Regla explícita y aplicación |
| Deducción única 10.83% | Pendiente | Parámetro + aplicación sobre bruto período |
| BMC + excepciones | Pendiente | Lógica de base mínima y condiciones de excepción |
| Renta mensual + prorrateo quincenal | Pendiente | Tramos, créditos y asignación por período |
| Neto final | Pendiente | Fórmula final y orden de cálculo |

### Entregable de la fase
- Matriz de auditoría inicial con reglas y criterio de evaluación. ?

---

## Fase 1 — Inventario técnico del flujo de cálculo

**Estado:** ? COMPLETADA

### Objetivo
Mapear extremo a extremo dónde se calcula cada monto.

### Resultado de la fase
Se identificaron los componentes reales del sistema y la ruta técnica del cálculo de planilla, incluyendo puntos de entrada, cálculo por empleado, deducciones, horas extra, feriados y consumo de configuración runtime.

### Mapa técnico E2E (actual)

| Etapa | Componente | Evidencia (archivo / método) | Función en el flujo |
|---|---|---|---|
| Disparo de planilla | Endpoint ejecución | `ApiBackend/Endpoints/PayrollRunEndpoints.cs` ? `POST /api/payroll-runs/execute/{periodUuid}` | Valida período actual y ejecuta planilla |
| Orquestación principal | Use case nómina | `Aplicacion/UseCases/PayrollUseCase.cs` ? `ExecutePayroll(Guid payrollPeriodUuid)` | Carga settings runtime, crea `PayrollRun`, recorre empleados activos |
| Cálculo por empleado | Generación de colilla | `PayrollUseCase.cs` ? `GeneratePayslip(PayrollRun, PayrollPeriod, Employee)` | Calcula bruto, agrega earnings, aplica deducciones, persiste colilla |
| Salario base período | Asistencia vs jornada | `PayrollUseCase.cs` ? `CalculateBaseSalaryByAttendance(...)` | Ajusta salario base según horas trabajadas/esperadas |
| Incapacidades | Ajuste al bruto | `PayrollUseCase.cs` ? `CalculateIncapacityAdjustment(...)` | Reduce pago por reglas de incapacidad aprobada (`INC`) |
| Horas extra | Entrada y aprobación | `Aplicacion/UseCases/OvertimeUseCase.cs` ? `RequestOvertime(...)`, `Approve(...)` | Crea `OvertimeRequest`/`OvertimeEntry` |
| Horas extra en nómina | Integración en bruto | `PayrollUseCase.cs` ? lectura de `OvertimeEntries` + `GetOvertimeMultiplier(...)` | Aplica multiplicadores al monto extra |
| Feriados | Integración en extra | `PayrollUseCase.cs` ? consulta `Holidays` + `GetOvertimeMultiplier(...)` | Multiplicador especial si feriado obligatorio |
| Deducciones estatutarias | Cálculo deducciones | `PayrollUseCase.cs` ? `ApplyStatutoryDeductions(...)` + `GetStatutoryRates()` | Calcula CCSS/BPOP + renta y crea `PayslipDeductions` |
| Deducciones adicionales | Deducciones empleado | `PayrollUseCase.cs` ? `ApplyEmployeeDeductions(...)` | Aplica deducciones activas del colaborador |
| Renta | Impuesto aplicado | `PayrollUseCase.cs` ? `CalculateIncomeTax(decimal gross)` | Calcula impuesto (actualmente con tramos en código) |
| Configuración runtime | Parámetros legales/laborales | `Aplicacion/Services/PayrollRuntimeSettingsService.cs` + `ApiBackend/Data/payroll-runtime-settings.json` + `Aplicacion/Options/PayrollCROptions.cs` | Fuente de configuración editable en runtime |
| API de settings | Gestión de parámetros | `ApiBackend/Endpoints/PayrollRuntimeSettingsEndpoints.cs` | `GET/PUT` settings runtime (Admin) |
| Consulta colillas | Consumo de resultados | `ApiBackend/Endpoints/PayslipEndpoints.cs` + `Aplicacion/UseCases/PayslipUseCase.cs` | Exposición de colillas y detalle |

### Variables críticas localizadas (origen técnico)

| Variable | Dónde se obtiene hoy | Evidencia |
|---|---|---|
| Salario base mensual | Contrato activo (`EmploymentContracts.BaseSalary`) | `PayrollUseCase.GeneratePayslip` |
| Horas ordinarias esperadas | Horario (`WorkSchedule`) y días hábiles del período | `CalculateBaseSalaryByAttendance` |
| Horas trabajadas reales | `Attendance.HoursWorked` | `CalculateBaseSalaryByAttendance` |
| Horas extra aprobadas | `OvertimeEntries.HoursApproved` | `GeneratePayslip` |
| Multiplicador extra | `PayrollCROptions.WorktimeRules/ HolidayRules` + tipo | `GetOvertimeMultiplier` |
| Feriado obligatorio | `Holidays.IsMandatory` | `GeneratePayslip` |
| Deducciones estatutarias | Tabla de tipos + tasas internas | `ApplyStatutoryDeductions` |
| Renta | Función de impuesto en código | `CalculateIncomeTax` |
| Neto | `Payslip.GrossEarnings - Payslip.TotalDeductions` | entidad/DTO de colilla |

### Fuente de parámetros identificada

1. **Runtime settings (JSON editable):**
   - `ApiBackend/Data/payroll-runtime-settings.json`
2. **Modelo de opciones:**
   - `Aplicacion/Options/PayrollCROptions.cs`
3. **Servicio de lectura/escritura runtime:**
   - `Aplicacion/Services/PayrollRuntimeSettingsService.cs`
4. **API para administrar settings:**
   - `ApiBackend/Endpoints/PayrollRuntimeSettingsEndpoints.cs`

### Observaciones de inventario (sin dictamen final aún)
- Existen parámetros runtime para BMC, límites de jornada y multiplicadores de overtime/feriado.
- La ruta de cálculo de deducciones estatutarias y renta está en `PayrollUseCase`.
- El cálculo de impuesto renta identificado se ejecuta sobre `gross` del período dentro de `ApplyStatutoryDeductions`.
- La integración explícita de permisos sin goce en el bruto no aparece como regla directa nominal; se revisará en detalle en Fase 3.

### Entregable de la fase
- Mapa de flujo de cálculo (archivo/método/responsabilidad). ?

---

## Fase 2 — Validación de parámetros legales y configurabilidad

**Estado:** ? COMPLETADA

### Objetivo
Verificar existencia, vigencia y trazabilidad de parámetros exigidos.

### Resultado de la fase
Se verificó la presencia de parámetros legales en configuración runtime y su uso en cálculo. Se detectaron brechas relevantes entre “parámetro existente” y “parámetro realmente aplicado”.

### Checklist legal de parámetros (evidencia)

| Parámetro legal | Estado | Evidencia técnica | Hallazgo |
|---|---|---|---|
| Deducción trabajador total 10.83% (CCSS+BPOP) **parametrizada** | `RIESGO` | `ApiBackend/Data/payroll-runtime-settings.json` (`EmployeeDeductionsRates`), `Aplicacion/Options/PayrollCROptions.cs`, `Aplicacion/Services/PayrollRuntimeSettingsService.cs` | Existe parametrización (5.5% + 4.33% + 1.0%). Pero en cálculo se usan tasas hardcodeadas en `PayrollUseCase.GetStatutoryRates()` en lugar de leer runtime settings. |
| Deducción trabajador 10.83% **como monto único auditable** | `FALTA` | `Aplicacion/UseCases/PayrollUseCase.cs` ? `ApplyStatutoryDeductions` | El sistema registra deducciones separadas por tipo (`CCSS_SEM`, `CCSS_IVM`, `BANCO_POPULAR_EMP`) y no como un único renglón consolidado de trabajador para auditoría solicitada. |
| BMC SEM ?346,789 e IVM ?324,590 | `OK` (existencia) / `RIESGO` (aplicación de excepciones) | `payroll-runtime-settings.json` (`MinimumContributoryBaseCrc`), `PayrollCROptions.SocialSecurity`, `PayrollUseCase.GetContributoryBase` | BMC existe y se aplica por código de deducción. Riesgo: excepciones se manejan como lista global y, si hay alguna, desactiva la lógica de BMC de forma general, sin causal por empleado/período. |
| Tramos de renta mensual 2026 configurables | `FALTA` | `PayrollUseCase.CalculateIncomeTax(decimal gross)` | Tramos están hardcodeados y no corresponden al esquema solicitado 2026 configurable. |
| Créditos fiscales renta (hijos/cónyuge) configurables | `FALTA` | `PayrollUseCase.CalculateIncomeTax` (sin créditos) y ausencia en `PayrollCROptions` | No existe parámetro ni aplicación de créditos fiscales mensuales. |
| Vigencia/versionado de parámetros legales | `RIESGO` | Runtime settings en JSON sin historial de vigencia | Hay configuración editable, pero sin modelo nativo de vigencia temporal (desde/hasta) para auditoría legal por período. |

### Detalle de evidencia clave

1. **Parámetros runtime presentes:**
   - `ApiBackend/Data/payroll-runtime-settings.json`
   - `Aplicacion/Options/PayrollCROptions.cs`
   - `Aplicacion/Services/PayrollRuntimeSettingsService.cs`

2. **Cálculo de deducciones estatutarias y renta:**
   - `Aplicacion/UseCases/PayrollUseCase.cs`
   - Métodos: `GetStatutoryRates`, `ApplyStatutoryDeductions`, `GetContributoryBase`, `CalculateIncomeTax`

3. **Brecha principal detectada en Fase 2:**
   - Existen parámetros runtime de seguridad social, pero el cálculo actual toma tasas internas hardcodeadas para deducciones estatutarias.

### Dictamen de Fase 2
- **Configurabilidad legal parcial:** existe para seguridad social/BMC, pero no completa para renta 2026 ni créditos.
- **Auditabilidad legal parcial:** falta consolidación explícita de deducción única trabajador 10.83% y manejo robusto de vigencias/excepciones.

### Datos seed necesarios
- **Para Fase 2:** no fue necesario cargar datos seed.
- **Para Fase 3/5 (anticipado):** sí podrían requerirse datos seed controlados para probar escenarios (permiso sin goce, horas extra, feriado y renta mensual con prorrateo).

### Entregable de la fase
- Checklist de parámetros legales: `OK/FALTA/RIESGO` + evidencia. ?

---

## Fase 3 — Auditoría de reglas de cálculo núcleo

**Estado:** ? COMPLETADA

### Objetivo
Validar fórmulas mínimas obligatorias.

### Resultado de la fase
Se compararon las fórmulas requeridas vs las fórmulas implementadas actualmente en código. Se identificaron brechas críticas en valor hora, permisos sin goce, pago de feriados y renta mensual/prorrateo.

### Dictamen por regla (núcleo)

| Regla | Estado | Fórmula requerida | Implementación actual encontrada | Evidencia |
|---|---|---|---|---|
| Valor por hora | `FALTA` | `salario_diario = salario_mensual / 30`; `valor_hora = salario_diario / horas_ordinarias_por_día` | Se usa `hourlyRate = contract.BaseSalary / 240m` para extras y un ajuste de salario base por ratio de asistencia (`actualHours/expectedHours`) en ordinario. No existe fórmula explícita normativa de valor hora por jornada diaria contractual. | `Aplicacion/UseCases/PayrollUseCase.cs` ? `GeneratePayslip`, `CalculateBaseSalaryByAttendance`, `GetScheduleDailyHours` |
| Permisos sin goce impactan bruto | `FALTA` | `horas_ordinarias_pagadas = max(horas_ordinarias_trabajadas - horas_permiso_sin_goce, 0)` | No existe descuento explícito por horas/días de permiso sin goce aprobado. El bruto ordinario se ajusta por asistencia general, pero no por regla nominal de permisos sin goce. | `PayrollUseCase.CalculateBaseSalaryByAttendance`; `LeaveRequestUseCase.RequestPermission` (sin integración a planilla) |
| Bruto período (ordinario + extra + feriado) | `RIESGO` | `bruto = ordinario + extra + feriado` con componentes separados | Se suma ordinario + overtime (cuando hay `OvertimeEntries`). Feriado no aparece como componente separado de pago por horas feriado trabajadas; depende de overtime aprobado en feriado. | `PayrollUseCase.GeneratePayslip`, `GetOvertimeMultiplier` |
| Horas extra 1.5× | `OK` (parcial operativo) | `pago_extra = horas_extra * valor_hora * 1.5` | Multiplicador 1.5 está implementado y configurable (`WorktimeRules.Overtime.Multiplier`). | `PayrollCROptions`, `payroll-runtime-settings.json`, `PayrollUseCase.GetOvertimeMultiplier` |
| Feriado obligatorio 2.0× | `RIESGO` | `pago_feriado = horas_feriado * valor_hora * 2.0` | Existe multiplicador 2.0 para overtime en feriado obligatorio, pero no se evidencia cálculo directo de horas feriado ordinarias trabajadas si no pasan por flujo de overtime aprobado. | `PayrollUseCase.GeneratePayslip`, `GetOvertimeMultiplier`, consulta `Holidays.IsMandatory` |
| Validación jornada total ? 12h/día | `FALTA VALIDACIÓN` | No exceder 12h totales (ordinaria+extra) | Existe parámetro `MaxTotalHoursPerDayIncludingOvertime`, pero no se aplica en validación efectiva de solicitud/aprobación en flujo principal identificado. | `PayrollCROptions.WorktimeRules.Overtime`, `OvertimeUseCase.RequestOvertime/Approve` |
| Deducción trabajador 10.83% sobre bruto período | `RIESGO` | `deduccion_ccss_total = bruto * 10.83%` | Se calcula por componentes separados (SEM/IVM/BPOP), equivalente funcional cercano al 10.83% pero no como monto único consolidado; tasas hardcodeadas en cálculo principal. | `PayrollUseCase.GetStatutoryRates`, `ApplyStatutoryDeductions` |
| Renta mensual + asignación quincenal | `FALTA` | impuesto mensual por tramos + créditos, luego prorrateo/asignación al período | Se calcula renta directamente sobre `gross` del período (`CalculateIncomeTax(gross)`) sin esquema mensual consolidado ni prorrateo quincenal ni créditos fiscales. | `PayrollUseCase.ApplyStatutoryDeductions`, `CalculateIncomeTax` |
| Neto período | `OK` (mecánico) / `RIESGO` (arrastre por reglas previas) | `neto = bruto - deduccion_ccss_total - renta_asignada` | Se materializa como `Payslip.GrossEarnings - Payslip.TotalDeductions`. Correcto aritméticamente, pero depende de reglas previas incompletas. | `PayrollUseCase.GeneratePayslip`; consumo en DTO/colilla |

### Fórmulas actuales observadas (resumen técnico)

1. **Ordinario actual (aprox):**
   - `gross_ordinario = contractBaseSalary * clamp(actualHoursWorked / expectedHours, 0..1)`
2. **Extra actual:**
   - `gross_extra = hoursApproved * (contractBaseSalary/240) * multiplier`
3. **Deducciones estatutarias actuales:**
   - SUMA de renglones por tipo (`CCSS_SEM`, `CCSS_IVM`, `BANCO_POPULAR_EMP`) sobre base contributiva.
4. **Renta actual:**
   - Función `CalculateIncomeTax(gross)` por período.
5. **Neto actual:**
   - `neto = gross - deductions`

### Conclusión técnica de Fase 3
- El motor actual **sí calcula y persiste planilla**, pero **no cumple íntegramente** las reglas mínimas solicitadas para auditoría legal en:
  - valor hora normativo,
  - permisos sin goce explícitos,
  - feriado como componente independiente,
  - renta mensual con prorrateo quincenal y créditos.

### Datos seed necesarios
- **Para Fase 3:** no fue necesario cargar seed adicional (análisis estático de código).
- **Para Fase 5 (obligatorio):** sí será necesario seed controlado para 2 escenarios numéricos reproducibles:
  1. Empleado con contrato activo y jornada definida.
  2. Período quincenal activo.
  3. Asistencias del período.
  4. Caso A: permiso sin goce aprobado en el período.
  5. Caso B: horas extra aprobadas + día feriado obligatorio trabajado.
  6. Deducción tipo `RENTA` activa para observar asignación de impuesto.

### Entregable de la fase
- Dictamen por regla: `OK/FALTA/RIESGO` con evidencia técnica. ?

---

## Fase 4 — Validaciones de control y cumplimiento operativo

**Estado:** ? COMPLETADA

### Objetivo
Revisar validaciones preventivas y riesgos de incumplimiento.

### Resultado de la fase
Se auditó la capa operativa para validar controles mínimos del proceso (horas extra, feriados, límites diarios, permisos sin goce e incapacidades/días no laborables). Se detectan controles implementados parcialmente y validaciones críticas ausentes.

### Checklist de validaciones operativas

| Control mínimo | Estado | Evidencia técnica | Hallazgo operativo |
|---|---|---|---|
| Horas extra a 1.5× | `OK` (parcial) | `PayrollUseCase.GetOvertimeMultiplier` + `PayrollCROptions.WorktimeRules.Overtime.Multiplier` | Multiplicador 1.5 implementado y configurable en runtime settings. |
| Feriado obligatorio trabajado a 2× | `RIESGO` | `PayrollUseCase.GeneratePayslip` + `GetOvertimeMultiplier` + `Holidays.IsMandatory` | Se aplica 2× cuando el trabajo en feriado pasa por overtime aprobado. Riesgo de no cubrir trabajo en feriado no canalizado como overtime. |
| Tope diario total ? 12h (ordinaria+extra) | `FALTA VALIDACIÓN` | `PayrollCROptions.WorktimeRules.Overtime.MaxTotalHoursPerDayIncludingOvertime` existe, pero `OvertimeUseCase.RequestOvertime/Approve` no lo aplica | Parámetro existe, no validación efectiva en la ruta operativa principal. |
| Permiso sin goce reduce bruto | `FALTA` | `LeaveRequestUseCase.RequestPermission` + `PayrollUseCase.GeneratePayslip/CalculateBaseSalaryByAttendance` | No hay regla explícita que descuente horas/días de permisos sin goce aprobados en el cálculo de bruto. |
| Incapacidades impactan pago | `OK` (con observación) | `PayrollUseCase.CalculateIncapacityAdjustment` | Existe ajuste de incapacidad (primeros días al 50%, luego sin pago). Debe revisarse alineación exacta con política legal/empresa en fase de remediación. |
| Días no laborables (fin de semana) en expectativa de horas | `OK` | `PayrollUseCase.CalculateBaseSalaryByAttendance` (excluye sábado/domingo) | Control presente para cálculo de horas esperadas. |
| Solicitud de horas extra sin asistencia completa | `OK` | `OvertimeUseCase.RequestOvertime` | Exige asistencia del día + check-in/check-out + horas trabajadas > 0. |
| Duplicidad de solicitud de horas extra por día | `OK` | `OvertimeUseCase.RequestOvertime` | Bloquea solicitud pendiente/aprobada para misma fecha. |
| Validación de tipo de tarifa de horas extra | `RIESGO` | `OvertimeUseCase.IsValidRateType` valida parámetro, pero `Approve` no asigna `RateType` en `OvertimeEntry` | Riesgo de inconsistencia: se valida tipo, pero el registro aprobado puede quedar sin tipo explícito en la ruta observada. |
| Control operativo de marcación asistencia | `OK` (parcial UX-operativo) | `AttendanceUseCase.CheckIn/CheckOut` | Check-in desde 15 min antes y cálculo de horas trabajadas en checkout; no es control legal de nómina por sí solo, pero sí soporte operativo. |

### Riesgos operativos consolidados (Fase 4)

1. **Riesgo alto:** ausencia de validación efectiva de tope diario total (12h).
2. **Riesgo alto:** permiso sin goce sin integración explícita al bruto.
3. **Riesgo medio-alto:** feriado 2× condicionado al flujo de overtime, no como componente independiente universal.
4. **Riesgo medio:** potencial inconsistencia de `RateType` en `OvertimeEntry` aprobado.

### Datos seed necesarios
- **Para Fase 4:** no fue necesario cargar seed (auditoría de código y reglas).
- **Para Fase 5:** sí será necesario seed funcional para demostrar casos de control en números reproducibles.

### Entregable de la fase
- Lista de validaciones `OK/FALTA` y riesgos operativos. ?

---

## Fase 5 — Simulación numérica obligatoria (2 escenarios)

**Estado:** ? COMPLETADA

### Objetivo
Demostrar el cálculo con ejemplos completos y auditables.

### Supuestos comunes para simulación (auditoría)
- Moneda: CRC.
- Esquema: quincenal.
- Salario base mensual: **?900,000.00**.
- Jornada ordinaria: **8 h/día**.
- Valor hora normativo de referencia (requerido):
  - `salario_diario = 900,000 / 30 = 30,000`
  - `valor_hora = 30,000 / 8 = 3,750`
- Deducción trabajador única objetivo: **10.83%** del bruto del período.
- Renta: para efectos de simulación se asigna **?0.00** (ingreso mensual de referencia bajo tramo exento según esquema 2026 solicitado).

> Nota de auditoría: los ejemplos usan la fórmula normativa esperada para mostrar resultado correcto objetivo, no necesariamente el cálculo actual del motor (que ya fue marcado con brechas en Fases 2–4).

---

## Escenario A — Con permiso sin goce

### Datos del escenario
- Horas ordinarias trabajadas quincena: **80 h**.
- Permiso sin goce: **8 h**.
- Horas extra: **0 h**.
- Horas feriado: **0 h**.

### DETALLE COMPLETO
1. **Pago ordinario**
   - `horas_ordinarias_pagadas = max(80 - 8, 0) = 72 h`
   - `pago_ordinario = 72 * 3,750 = 270,000`
2. **Pago horas extra**
   - `0 * 3,750 * 1.5 = 0`
3. **Pago feriado**
   - `0 * 3,750 * 2.0 = 0`
4. **Permiso sin goce (reducción visible)**
   - `8 * 3,750 = 30,000` (reducción ya reflejada al pagar 72h en vez de 80h)
5. **Bruto período**
   - `270,000 + 0 + 0 = 270,000`
6. **Deducción CCSS/BPOP (monto único)**
   - `270,000 * 10.83% = 29,241.00`
7. **Renta asignada al período**
   - `0.00`
8. **Neto final**
   - `270,000 - 29,241.00 - 0 = 240,759.00`

### CUADRO GENERAL — Escenario A

| Concepto | Fórmula aplicada | Monto (CRC) | Tipo |
|---|---|---:|---|
| Pago ordinario | `72 h * 3,750` | ?270,000.00 | SUMA |
| Pago horas extra | `0 h * 3,750 * 1.5` | ?0.00 | SUMA |
| Pago feriado | `0 h * 3,750 * 2.0` | ?0.00 | SUMA |
| **Bruto período** | `Ordinario + Extra + Feriado` | **?270,000.00** | **SUMA** |
| Deducción CCSS/BPOP (única) | `270,000 * 0.1083` | ?29,241.00 | DEDUCCIÓN |
| Renta período | Asignación mensual | ?0.00 | DEDUCCIÓN |
| **Neto final** | `270,000 - 29,241 - 0` | **?240,759.00** | **RESULTADO** |

---

## Escenario B — Con horas extra y feriado

### Datos del escenario
- Horas ordinarias trabajadas quincena: **80 h**.
- Permiso sin goce: **0 h**.
- Horas extra: **6 h**.
- Horas feriado obligatorio trabajado: **8 h**.

### DETALLE COMPLETO
1. **Pago ordinario**
   - `horas_ordinarias_pagadas = max(80 - 0, 0) = 80 h`
   - `pago_ordinario = 80 * 3,750 = 300,000`
2. **Pago horas extra**
   - `6 * 3,750 * 1.5 = 33,750`
3. **Pago feriado**
   - `8 * 3,750 * 2.0 = 60,000`
4. **Permiso sin goce**
   - `0 * 3,750 = 0`
5. **Bruto período**
   - `300,000 + 33,750 + 60,000 = 393,750`
6. **Deducción CCSS/BPOP (monto único)**
   - `393,750 * 10.83% = 42,647.63`
7. **Renta asignada al período**
   - `0.00`
8. **Neto final**
   - `393,750 - 42,647.63 - 0 = 351,102.37`

### CUADRO GENERAL — Escenario B

| Concepto | Fórmula aplicada | Monto (CRC) | Tipo |
|---|---|---:|---|
| Pago ordinario | `80 h * 3,750` | ?300,000.00 | SUMA |
| Pago horas extra | `6 h * 3,750 * 1.5` | ?33,750.00 | SUMA |
| Pago feriado | `8 h * 3,750 * 2.0` | ?60,000.00 | SUMA |
| **Bruto período** | `Ordinario + Extra + Feriado` | **?393,750.00** | **SUMA** |
| Deducción CCSS/BPOP (única) | `393,750 * 0.1083` | ?42,647.63 | DEDUCCIÓN |
| Renta período | Asignación mensual | ?0.00 | DEDUCCIÓN |
| **Neto final** | `393,750 - 42,647.63 - 0` | **?351,102.37** | **RESULTADO** |

---

### Validación de consistencia de escenarios
- Se aplicó 1.5× en horas extra.
- Se aplicó 2.0× en feriado.
- Se reflejó permiso sin goce como reducción real de horas pagadas.
- Se mostró deducción trabajador como monto único (10.83%).
- Se mostró renta del período como componente separado.

### Datos seed requeridos para reproducir en sistema (solo si se desea prueba ejecutable)
Si querés ejecución real dentro del sistema (no solo simulación), se recomienda seed funcional con:
1. 1 empleado activo con contrato y jornada de 8h.
2. 1 período quincenal activo.
3. Asistencias base (80h equivalentes).
4. Escenario A: permiso sin goce aprobado por 8h.
5. Escenario B: 6h extra aprobadas y 8h en feriado obligatorio trabajado.

### Entregable de la fase
- 2 cuadros generales + 2 detalles completos con números reproducibles. ?

---

## Fase 6 — Informe final de auditoría

**Estado:** ? COMPLETADA

### Objetivo
Entregar resultado consolidado para decisión.

### Resultado ejecutivo
El sistema **opera y genera colillas**, pero el cumplimiento frente a las reglas solicitadas de auditoría de nómina CR es **parcial**.

- **Fortalezas:** motor funcional, overtime configurable, BMC parametrizado, cálculo de incapacidad implementado, neto mecánicamente correcto.
- **Brechas críticas:** valor hora normativo explícito, permisos sin goce integrados a bruto, deducción trabajador consolidada 10.83%, renta mensual con tramos/créditos 2026 y prorrateo quincenal.

---

## Checklist consolidado final (`OK / FALTA / RIESGO`)

| Regla / control | Estado final | Evidencia principal |
|---|---|---|
| Valor por hora normativo (`mensual/30/hora_jornada`) | `FALTA` | `PayrollUseCase.GeneratePayslip`, `CalculateBaseSalaryByAttendance` |
| Permisos sin goce reducen bruto explícitamente | `FALTA` | `LeaveRequestUseCase.RequestPermission` sin integración en nómina |
| Bruto período (ordinario+extra+feriado como componentes claros) | `RIESGO` | `PayrollUseCase.GeneratePayslip` |
| Horas extra 1.5× | `OK` (parcial) | `GetOvertimeMultiplier`, runtime settings |
| Feriado obligatorio 2.0× | `RIESGO` | Condicionado al flujo de overtime aprobado |
| Deducción trabajador total 10.83% (monto único auditable) | `FALTA` | Deducciones separadas por código en `ApplyStatutoryDeductions` |
| BMC (SEM/IVM) | `OK` (existencia) / `RIESGO` (excepciones) | `GetContributoryBase`, runtime settings |
| Renta mensual + prorrateo quincenal | `FALTA` | `CalculateIncomeTax(gross)` por período |
| Créditos fiscales renta (hijo/cónyuge) | `FALTA` | No hay parámetros ni aplicación |
| Neto final | `OK` (mecánico) / `RIESGO` (arrastre) | `GrossEarnings - TotalDeductions` |
| Tope jornada diaria total ? 12h | `FALTA VALIDACIÓN` | Parámetro existe, no aplicación efectiva |

---

## Parámetros legales requeridos y estado

| Parámetro | Estado | Observación |
|---|---|---|
| Tasa total trabajador 10.83% | `RIESGO` | Parametrizada en runtime, pero cálculo principal usa hardcode para estatutarias |
| BMC SEM/IVM | `OK` (base) / `RIESGO` (excepción) | Excepciones no modeladas por causal/período/empleado |
| Tramos renta 2026 | `FALTA` | Hardcode actual no alineado al esquema solicitado configurable |
| Créditos hijo/cónyuge | `FALTA` | No existen en settings ni cálculo |
| Vigencia de parámetros legales | `RIESGO` | Sin versionado temporal formal |

---

## Casos borde mínimos (estado de cobertura)

| Caso borde | Cobertura actual |
|---|---|
| Ingreso mitad de mes | `RIESGO` (no auditado como regla explícita de base/renta mensual) |
| Salida mitad de mes | `RIESGO` |
| Permisos sin goce parciales | `FALTA` (integración explícita a bruto) |
| Permisos sin goce totales | `FALTA` |
| Incapacidades | `OK` (con observación de validación legal fina) |
| Salario variable por horas extra | `OK` (parcial, dependiente de overtime aprobado) |

---

## Plan de remediación priorizado

> Prioridad orientada a riesgo legal/auditabilidad. Se propone primero resolver en capa de aplicación y configuración; cambios de BD solo si son estrictamente necesarios.

### Prioridad P0 (crítico legal)

1. **Renta mensual + prorrateo quincenal + créditos fiscales**
   - Estado actual: `FALTA`.
   - Acción recomendada (sin BD):
     - Implementar servicio de cálculo mensual acumulado por empleado y mes.
     - Aplicar tramos 2026 configurables + créditos hijo/cónyuge.
     - Asignar impuesto al período por prorrata o 50/50 con ajuste final.
   - Sugerencia BD (opcional, solo auditabilidad): tabla de snapshot de cálculo fiscal mensual por empleado/período.

2. **Permiso sin goce integrado al bruto**
   - Estado actual: `FALTA`.
   - Acción recomendada (sin BD):
     - Integrar `LeaveRequest` aprobado con `PaidPolicy = UNPAID` al cálculo de horas ordinarias pagadas.
     - Fórmula mínima: `max(horas_ordinarias_trabajadas - horas_sin_goce, 0)`.

3. **Deducción trabajador única 10.83% auditable**
   - Estado actual: `FALTA`.
   - Acción recomendada (sin BD):
     - Mantener internamente componentes si se requiere, pero agregar renglón de salida consolidado para auditoría/colilla/reporte.

### Prioridad P1 (alto impacto)

4. **Valor hora normativo explícito y parametrizable por jornada**
   - Estado actual: `FALTA`.
   - Acción recomendada (sin BD):
     - Introducir función estándar: `salario_mensual / 30 / horas_jornada`.
     - Usar la misma base para ordinario, extra y feriado.

5. **Validación efectiva de tope 12h/día (ordinaria+extra)**
   - Estado actual: `FALTA VALIDACIÓN`.
   - Acción recomendada (sin BD):
     - En solicitud/aprobación de overtime, validar horas ordinarias del día + horas extra solicitadas/aprobadas ? máximo configurado.

6. **Feriado como componente explícito de pago (no solo overtime)**
   - Estado actual: `RIESGO`.
   - Acción recomendada (sin BD):
     - Modelar en cálculo de período el componente `pago_feriado` directo cuando corresponda, aunque no haya overtime formal.

### Prioridad P2 (gobernanza/auditoría)

7. **Eliminar hardcode de tasas estatutarias en cálculo principal**
   - Estado actual: `RIESGO`.
   - Acción recomendada (sin BD):
     - Consumir siempre `PayrollRuntimeSettingsService` para tasas empleador/trabajador.

8. **Mejorar manejo de excepciones BMC por causal**
   - Estado actual: `RIESGO`.
   - Acción recomendada (sin BD):
     - Regla de excepciones evaluada por empleado/período y tipo causal (ingreso/salida parcial, >15 días sin goce/incapacidad).
   - Sugerencia BD (opcional): catálogo de causales + bitácora por período para trazabilidad legal.

9. **Trazabilidad de vigencia legal de parámetros**
   - Estado actual: `RIESGO`.
   - Acción recomendada (sin BD):
     - Versionar archivos de settings por período y registrar hash/fecha aplicada al `PayrollRun`.
   - Sugerencia BD (opcional): tabla de versionado de parámetros con `effectiveFrom/effectiveTo`.

---

## Dictamen final

- **Cumplimiento actual:** **PARCIAL**.
- **Riesgo regulatorio/contable:** **MEDIO-ALTO** hasta cerrar P0.
- **Recomendación:** ejecutar remediación en orden `P0 ? P1 ? P2`, re-correr validación con escenarios de Fase 5 y cerrar con pruebas de regresión de nómina.

### Entregable de la fase
- Informe final ejecutivo + técnico con checklist consolidado y plan de remediación priorizado. ?

---

## Criterios de aceptación del trabajo

Se considera auditoría completa cuando:
- Existen evidencias técnicas por cada regla.
- Se entregan los 2 ejemplos numéricos en formato solicitado.
- Se identifican claramente `FALTA` y `RIESGO` con impacto.
- Se proponen correcciones accionables sin imponer cambios de BD.

---

## Notas de implementación (sin ejecutar cambios aún)

- Este plan es de revisión y validación; **no ejecuta cambios**.
- Si al auditar se detecta ausencia de parametrización legal, se documentará como `FALTA` con opción de solución en capa de aplicación primero.

---

## Avance de implementación de remediación

### Estado actual
- `P0.1` Renta mensual + prorrateo quincenal (sin créditos): ? IMPLEMENTADO
- `P0.2` Permiso sin goce integrado al bruto: ? IMPLEMENTADO
- `P0.3` Deducción única CCSS+BPOP auditable: ? IMPLEMENTADO
- `P1.4` Valor hora normativo explícito y parametrizable por jornada: ? IMPLEMENTADO
- `P1.5` Validación efectiva de tope 12h/día (ordinaria+extra): ? IMPLEMENTADO
- `P1.6` Feriado como componente explícito de pago: ? IMPLEMENTADO
- `P2.7` Eliminación de hardcode de tasas estatutarias en cálculo principal y recálculo de colillas: ? IMPLEMENTADO
- `P2.8` Excepciones BMC por causal (sin cambios estructurales): ? IMPLEMENTADO
- `P2.9` Trazabilidad de parámetros legales por corrida: ? IMPLEMENTADO

### Confirmaciones de restricción solicitada
- No se realizaron cambios estructurales de base de datos (sin nuevas tablas/columnas).
- No se aplicaron créditos fiscales de hijo/cónyuge en el cálculo de renta.

### Archivos ajustados en P0/P1/P2
- `Aplicacion/UseCases/PayrollUseCase.cs`
  - Integración de permisos sin goce (`PaidPolicy = UNPAID`) al cálculo de salario base.
  - Deducción consolidada `CCSS_BPOP_TOTAL` en una sola línea.
  - Renta mensual con asignación por período (prorrateada), sin créditos.
  - Consumo de tasas de deducción desde runtime settings (sin hardcode de tasas trabajador).
  - Valor hora normativo (`salario_mensual / 30 / horas_jornada`) como base de cálculo.
  - Componente explícito de pago por trabajo en feriado obligatorio.
  - Excepciones BMC por causal (ingreso/salida parcial y >15 días sin goce/incapacidad).
  - Snapshot auditable de parámetros runtime por corrida en `Data/payroll-runtime-snapshots` con hash SHA-256.
- `Aplicacion/UseCases/OvertimeUseCase.cs`
  - Validación operativa de tope diario total (horas trabajadas + horas extra solicitadas/aprobadas <= máximo configurado).
  - Asignación explícita de `RateType` en entrada aprobada para evitar nulos.
- `Aplicacion/UseCases/PayslipUseCase.cs`
  - Recálculo de deducciones alineado a P0/P2 (sin hardcodes de tasas estatutarias).
  - Aplicación de renta mensual prorrateada sin créditos en recálculo de colillas.
  - Excepciones BMC por causal en recálculo.
- `Aplicacion/Options/PayrollCROptions.cs`
  - Configuración de tramos de renta mensual (`IncomeTax.MonthlyBrackets`).
- `ApiBackend/Data/payroll-runtime-settings.json`
  - Tramos de renta mensual 2026 configurables.
- `Aplicacion/Services/PayrollRuntimeSettingsService.cs`
  - Validación de tramos de renta en configuración runtime.
- `Aplicacion/UseCases/Pruebas/SystemSeedUseCase.cs`
  - Seed de deducción `CCSS_BPOP_TOTAL`.
  - Seed de tipo de earning `HOLIDAY`.

### Nota de datos seed
- Si querés validar P0/P1/P2 end-to-end en ambiente limpio, ejecutar seed para asegurar existencia de:
  - `RENTA`
  - `CCSS_BPOP_TOTAL`
  - `HOLIDAY`
  - tipos base ya existentes (`CCSS_SEM`, `CCSS_IVM`, `BANCO_POPULAR_EMP`, `BASE`, `OT`).
