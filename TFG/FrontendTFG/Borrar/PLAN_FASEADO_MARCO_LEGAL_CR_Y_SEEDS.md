# Plan Faseado — Marco Legal CR + Seeds (aplicable por etapas)

## 0) Objetivo

Implementar validaciones mínimas de planilla CR según `cr-payroll-min-validate-v1`, **sin modificar estructura de base de datos**, y dejar `SystemSeedUseCase` + `DemoDataSeedUseCase` listos para operación y pruebas integrales.

---

## 1) Restricción confirmada (obligatoria)

- ? No crear tablas nuevas.
- ? No alterar tablas existentes.
- ? Sí agregar y ajustar **datos seed** necesarios para que el sistema funcione correctamente.

---

## 2) Hallazgos rápidos (estado actual)

### 2.1 Gaps legales vs JSON
- Falta parametrización completa de cargas sociales (empleado + patrono).
- Falta base mínima contributiva (`SEM`, `IVM`) con excepciones.
- Falta capa de validación de jornada/horas extra (límites diarios/semanales).
- Falta regla formal de feriados trabajados.
- Falta capa unificada para vacaciones, preaviso, cesantía, incapacidad.
- Redondeo legal no centralizado por política configurable.

### 2.2 Gaps de seeds detectados
- `SystemSeedUseCase`:
  - Roles seed no están alineados con el sistema actual (`ADMIN/HR/EMPLOYEE` vs `Admin/RRHH/Director/Colaborador`).
  - Falta `EarningType BONUS`.
  - Falta semilla de deducciones legales adicionales y convención de códigos para deducciones porcentuales.
  - Debe dejar listos los catálogos mínimos para operar (roles, tipos, jornadas, permisos).

- `DemoDataSeedUseCase`:
  - `SeedAttendance` intenta múltiples `CheckIn` del mismo día (la mayoría fallan por regla actual).
  - Crea `Department`/`JobPosition` después del empleado y no los enlaza al momento de creación.
  - Usa deducción CCSS como monto fijo en demo; debe alinearse al modelo porcentual por código.
  - Falta cobertura suficiente de escenarios para validar todo el flujo del sistema.

---

## 3) Datos seed mínimos obligatorios (sin tocar esquema)

Estos datos deben quedar garantizados por `SystemSeedUseCase`:

1. **Roles**
   - `Admin`
   - `RRHH`
   - `Director`
   - `Colaborador`

2. **EarningTypes**
   - `BASE`
   - `OT`
   - `BONUS`

3. **DeductionTypes base planilla**
   - `CCSS_SEM`
   - `CCSS_IVM`
   - `BANCO_POPULAR_EMP` (o equivalente definido)
   - Códigos de deducciones porcentuales bajo convención acordada (`...%`, `PCT_...`, etc.)

4. **WorkSchedules**
   - Jornada Diurna
   - Jornada Nocturna
   - Jornada Mixta

5. **LeaveTypes mínimos**
   - Vacaciones
   - Incapacidad
   - Maternidad
   - Paternidad
   - Permisos pagados/no pagados

> Regla: `SystemSeedUseCase` debe ser idempotente (se puede ejecutar varias veces sin duplicar ni romper datos).

---

## 4) Plan por fases (actualizado)

## Fase 1 — Configuración legal CR centralizada

**Objetivo:** mover el JSON legal a configuración (`appsettings.json`) sin tocar BD.

**Tareas:**
- Crear sección `PayrollCR` en `ApiBackend/appsettings.json`.
- Crear DTO/opciones fuertemente tipadas (`PayrollCROptions`).
- Inyectar opciones en `PayrollUseCase` y servicios de validación.

**Salida:** tasas/reglas legales parametrizadas en configuración.

---

## Fase 2 — Fortalecer `SystemSeedUseCase` (catálogo base operativo)

**Objetivo:** que una instalación limpia quede funcional para operar/probar.

**Tareas:**
- Corregir nombres y niveles de roles para coincidir con autenticación/autorización actual.
- Incluir `BONUS` en `EarningType`.
- Completar deducciones mínimas requeridas por nómina y validaciones.
- Verificar compatibilidad de seeds con lógica de deducciones porcentuales por código.
- Asegurar idempotencia total.

**Salida:** seed de sistema listo y estable.

---

## Fase 3 — Fortalecer `DemoDataSeedUseCase` (dataset amplio de pruebas)

**Objetivo:** poblar datos de demo suficientes para validar flujos end-to-end.

**Tareas:**
- Crear múltiples empresas/departamentos/puestos/empleados.
- Generar contratos con distintas vigencias y jornadas.
- Generar asistencias realistas (completas, incompletas, tardías, sin marca).
- Generar solicitudes de horas extra (aprobadas antes y después de corte).
- Generar solicitudes de permisos con distintos estados.
- Generar deducciones fijas y porcentuales en empleados.
- Generar corridas de nómina y colillas para validar reportes.

**Salida:** data de demo robusta para pruebas funcionales y UAT.

---

## Fase 4 — Validaciones mínimas de cargas sociales

**Objetivo:** cumplir tests mínimos T1/T2 del JSON.

**Tareas:**
- Implementar cálculo empleado/patrono por parámetros.
- Aplicar bases mínimas contributivas y excepciones configurables.
- Unificar redondeo (`HALF_UP`, `money_decimals`, `rate_decimals`).

**Salida:** motor de deducciones/aportes legalmente parametrizado.

---

## Fase 5 — Jornada, horas extra y feriados

**Objetivo:** cumplir T3 y reglas laborales base.

**Tareas:**
- Validar máximos jornada diurna/nocturna/mixta.
- Validar tope diario con extras (`<=12h`).
- Reforzar cálculo de feriado trabajado (2.0 base + 1.5 extra cuando aplique).

**Salida:** control legal de tiempo trabajado y pago extra.

---

## Fase 6 — Aguinaldo, vacaciones, incapacidad, liquidación

**Objetivo:** cubrir reglas mínimas del bloque legal.

**Tareas:**
- Aguinaldo: validar período 1 dic–30 nov y fórmula `/12`.
- Vacaciones: acumulación y pago proporcional al terminar.
- Incapacidad: días 1–3 patrono 50%, desde día 4 parametrizable.
- Liquidación: preaviso y cesantía por tramos parametrizados.

**Salida:** validaciones de cierre laboral y prestaciones mínimas.

---

## Fase 7 — Reportería legal + pruebas de aceptación

**Objetivo:** evidencia de cumplimiento y blindaje de regresión.

**Tareas:**
- Reportes de validación legal por colaborador/planilla.
- Exportables CSV/PDF.
- Pruebas automáticas para `T1..T4` y casos borde.
- **Reporte de total pagado por cada payslip (neto por colaborador).**
- **Reporte de total que debe pagar el patrono por todos los colaboradores (costo patronal empresa).**

**Salida:** trazabilidad + pruebas de compliance.

> Estado: **Fase 7 iniciada** con reportes de nómina por colilla y costo patronal total en módulo de Reportes.

---

## 5) Orden recomendado de ejecución

1. Fase 2 (`SystemSeedUseCase`)
2. Fase 3 (`DemoDataSeedUseCase`)
3. Fase 1 (config legal en appsettings)
4. Fase 4 (cargas sociales)
5. Fase 5 (jornada/extra/feriados)
6. Fase 6 (aguinaldo/vac/incap/liquidación)
7. Fase 7 (reportes + tests)

---

## 6) Entregable por iteración

En cada fase te entrego:
- lista exacta de archivos a tocar,
- cambios concretos por clase/endpoint,
- criterios de aceptación verificables,
- pruebas manuales y automáticas.

---

## 7) Próximo paso sugerido

Iniciar ahora con **Fase 2 (`SystemSeedUseCase`)** para dejar la base mínima de funcionamiento, y continuar con **Fase 3 (`DemoDataSeedUseCase`)** para tener datos de prueba completos en todo el sistema.
