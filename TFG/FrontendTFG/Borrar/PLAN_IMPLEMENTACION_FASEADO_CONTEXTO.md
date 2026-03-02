# Plan de Implementación Faseado (Sin Modificar BD)

## 1) Contexto y reglas confirmadas

- Proyecto con `ApiBackend` + `FrontendTFG` (Blazor WebAssembly) en `.NET 10`.
- **No se permite modificar esquema de base de datos**:
  - No crear tablas nuevas.
  - No alterar tablas existentes.
- Autenticación en `FrontendTFG` basada en JWT/token (sin cookie handlers).
- Deducciones porcentuales: **usar convención en `DeductionType.Code` (Opción A)**.
- `WorkSchedule` es **crítico** para asistencia y puntualidad.
- Configuración de sistema: `appsettings.json`.
- Validación de porcentaje `<= 100%`: solo frontend.
- Horas extra:
  - Se calculan automáticamente.
  - Solo entran en nómina si fueron aprobadas antes del corte de 24h.
  - Si no, pasan al siguiente período de pago.
- Contratos:
  - Se pueden editar en runtime.
  - Deben afectar solo nóminas futuras (no históricas).

---

## 2) Respuestas funcionales confirmadas

1. Deducciones porcentuales: **usar Opción A** por código en `DeductionType.Code`.
2. Página de horas extra:
   - Colaborador: crear/ver solicitudes.
   - Director: aprobar/rechazar.
   - Cálculo lo hace nómina automáticamente.
3. Contrato:
   - Editable en runtime.
   - `CreatedAt` solo auditoría mínima.
   - Revisar y validar lógica de vigencia con el modelo/contexto actual.
4. Bonos manuales:
   - Se puede crear `PayslipEarning` con `EarningType = BONUS`.
   - Validar recálculo de totales en backend.
5. `WorkSchedule`:
   - Define horario esperado de trabajo.
   - Se usa para sistema de marcas y para detectar entradas tardías.
6. Configuración: solo `appsettings.json`.
7. Validación porcentaje: frontend.
8. Compatibilidad: pocos datos históricos, se espera continuidad funcional.

---

## 3) Errores y mejoras solicitadas

1. El botón de logout no funciona del todo.
2. En Seguridad, un admin debe poder cambiar contraseña de un usuario.
3. El botón de login requiere doble clic; debe funcionar con un clic.
4. Cambiar el logo/icono de Aguinaldo.

---

## 4) Hallazgos técnicos actuales (estado observado)

- `PayrollUseCase`:
  - Toma contrato activo y calcula base, horas extra, deducciones.
  - Deducciones estatutarias hardcodeadas (`CCSS_*`).
  - Deducciones de empleado actualmente tratadas como monto fijo.
- Horas extra:
  - Flujo de solicitud/aprobación existe.
  - Falta endurecer el criterio de corte de aprobación para nómina.
- Seguridad:
  - Existe activación/desactivación de cuentas.
  - Falta flujo completo de reset/cambio de contraseña por admin en módulo de Seguridad.
- Sesión:
  - Hay limpieza de tokens en frontend, pero hay que consolidar logout end-to-end.
- UI:
  - Aguinaldo usa icono tipo Excel actualmente.

---

## 5) Plan por fases

## Fase 0 — Estabilización de autenticación/sesión

**Objetivo:** resolver fricción de acceso primero.

- Corregir logout completo (cliente + backend).
- Corregir login para que funcione al primer clic.
- Validar flujo: login -> navegación -> logout -> login.

**Salida esperada:** sesión estable sin doble clic ni logout parcial.

---

## Fase 1 — Seguridad: cambio de contraseña por admin

**Objetivo:** permitir al admin restablecer/cambiar contraseña de usuarios.

- Endpoint backend dedicado en seguridad.
- DTO específico para cambio/reset.
- Acción UI en `Pages/RRHH/Seguridad.razor`.
- Invalidar tokens/sesión previa al cambio de contraseña.

**Salida esperada:** admin puede cambiar contraseña de forma segura.

---

## Fase 2 — Deducciones porcentuales (Opción A)

**Objetivo:** soportar deducciones porcentuales sin tocar BD.

- Parsear `DeductionType.Code` para distinguir fijo vs porcentaje.
- Mantener compatibilidad con deducciones existentes.
- Validar `% <= 100` en frontend.

**Salida esperada:** nómina calcula deducciones fijas y porcentuales correctamente.

---

## Fase 3 — Horas extra con corte 24h

**Objetivo:** aplicar regla de negocio del corte.

- Filtrar inclusión de horas extra por aprobación previa al cutoff.
- Aprobaciones tardías pasan al siguiente período.
- Probar casos borde (aprobado justo antes/después del corte).

**Salida esperada:** horas extra respetan corte de nómina.

---

## Fase 4 — Contratos con efecto solo futuro

**Objetivo:** evitar retroactividad en nóminas cerradas.

- Definir selección de contrato por vigencia del período.
- Garantizar que cambios nuevos no alteren cálculos históricos.

**Salida esperada:** contratos impactan solo períodos futuros.

---

## Fase 5 — WorkSchedule aplicado a asistencia

**Objetivo:** usar horario en marcas y puntualidad.

- Determinar horario activo por contrato.
- Calcular tardías comparando marca vs hora de entrada esperada.
- Exponer información en endpoints/DTOs de asistencia.

**Salida esperada:** asistencia con puntualidad real por colaborador.

---

## Fase 6 — Bonos manuales + consistencia de colilla

**Objetivo:** permitir bonos manuales sin romper totales.

- Alta de `PayslipEarning` tipo BONUS.
- Recalcular totales de colilla de forma consistente.

**Salida esperada:** colillas coherentes tras bonos manuales.

---

## Fase 7 — Reportes + ajustes visuales

**Objetivo:** completar visibilidad de gestión y cierre de UI.

- Cambiar icono/logo de Aguinaldo.
- Completar reportes de asistencia.
- Validar reportes por rol.

**Salida esperada:** módulo de reportes y UI finalizados.

---

## 6) Requerimiento adicional de reportes (nuevo)

Además de los reportes actuales, se debe incluir explícitamente:

1. **Reporte de entradas tardías por colaborador**
   - Agrupado por colaborador.
   - Con período de fechas.
   - Con total de tardías y detalle por día.

2. **Reporte de asistencia general**
   - Vista global por rango de fechas.
   - Estado de asistencia (completo, incompleto, sin marca, tardía).
   - Filtros por empresa/departamento/colaborador.

---

## 7) Recomendación de orden de ejecución

1. Fase 0
2. Fase 1
3. Fase 3
4. Fase 2
5. Fase 4
6. Fase 5
7. Fase 6
8. Fase 7

---

## 8) Criterios de aceptación globales

- Sin cambios de BD.
- Sin romper compatibilidad de datos existentes.
- Flujo de login/logout estable.
- Admin puede gestionar contraseñas.
- Nómina respeta deducciones porcentuales por código y corte de horas extra.
- Contratos no recalculan histórico.
- Asistencia refleja tardías.
- Reportes incluyen tardías por colaborador y asistencia general.
