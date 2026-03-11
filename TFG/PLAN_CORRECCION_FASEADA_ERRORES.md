# Plan de corrección por fases

## Objetivo
Corregir los 25 puntos reportados de forma controlada, priorizando:
1) integridad funcional,
2) consistencia de UX,
3) reglas de negocio de nómina,
4) seguridad/roles.

---

## Agrupación de problemas por dominio

## A. Horas extra, asistencia y solicitudes
- **(1)** Horas extra permite enviar solicitud con horas vacías.
- **(3)** Poder cancelar solicitud de horas extra en estado pendiente.
- **(4)** En aprobación de solicitudes, mostrar motivo.
- **(5)** En mis solicitudes, mostrar razón de rechazo.
- **(17)** Coherencia entre `Mi Asistencia` y `Reportes > Asistencia`.
- **(18)** Mostrar hora de entrada/salida esperada en reportes y mi asistencia.
- **(20)** Horas en reportes en UTC en vez de hora correcta para usuario.

## B. Formato, UX y textos
- **(2)** Unificar formato de fecha a `dd/MM/yyyy`.
- **(12)** Eliminar símbolos `?` en cálculos/liquidación.
- **(16)** Cambiar “Empleados” por “Colaboradores”.
- **(22)** Cambiar “corridas” por “ejecuciones de planilla / planillas ejecutadas”.

## C. Nómina, deducciones y aguinaldo
- **(9)** Rebaja CCSS porcentual sobre ingresos brutos del período.
- **(10)** Aguinaldo solo sobre salarios pagados; eliminar fallback a salario base.
- **(19)** Quitar cuadro de calendario en nómina.
- **(21)** “Total pagado por payslip” moverlo a página separada y renombrar a “Total pagado por colaborador”.

## D. Empleados y mantenimientos
- **(6)** Cédula única al crear empleado.
- **(11)** Mejorar UX de moneda/salario base en agregar/editar empleado.
- **(14)** En mantenimiento > ingresos, mostrar campo código al crear ingreso.
- **(15)** Quitar botón eliminar de gestión de empleados.

## E. Seguridad y cuentas
- **(7)** Revisar mensajes de error en creación/edición de usuario.
- **(23)** Empleado despedido no puede reactivar cuenta.
- **(24)** En tabla de roles, mostrar solo nombre del rol.
- **(25)** No permitir desactivar la cuenta actualmente autenticada.

## F. Reportes y liquidación
- **(13)** Mover historial de liquidación a reportes y agregar botón buscar con filtros.

---

## Plan por fases

## Fase 1 — Correcciones críticas de validación y reglas de negocio
**Incluye:** 1, 6, 9, 10, 23, 25  
**Motivo:** Evita errores funcionales y de seguridad de mayor impacto.

### Entregables
- Validaciones frontend+backend para horas extra y cédula única.
- Reglas de nómina/aguinaldo ajustadas según negocio.
- Restricciones de seguridad para reactivación/desactivación de cuentas.

### Criterios de aceptación
- No se puede enviar horas extra sin valor válido.
- No se puede crear colaborador con cédula repetida.
- Deducción CCSS calculada sobre bruto del período.
- Aguinaldo solo con históricos pagados.
- No se puede reactivar despedido ni auto-desactivarse.

---

## Fase 2 — Solicitudes, horas extra y coherencia de asistencia
**Incluye:** 3, 4, 5, 17, 18, 20  
**Motivo:** Resolver flujo operativo diario (colaborador/director/RRHH).

### Entregables
- Cancelación de horas extra pendientes.
- Motivo visible en aprobación.
- Razón de rechazo visible en mis solicitudes.
- Criterios unificados entre mi asistencia y reportes.
- Horas esperadas entrada/salida visibles.
- Conversión horaria consistente (sin UTC visible al usuario final).

### Criterios de aceptación
- Solicitud pendiente de horas extra puede cancelarse.
- Aprobador ve motivo completo.
- Solicitante ve razón de rechazo.
- Misma lógica de estado entre pantallas de asistencia.
- Horarios mostrados con formato y zona coherentes.

---

## Fase 3 — UX transversal, formatos y nomenclatura
**Incluye:** 2, 11, 12, 16, 22  
**Motivo:** Homogeneidad visual y menor fricción de uso.

### Entregables
- Estandarización de fecha `dd/MM/yyyy`.
- Formateo correcto de moneda/salario base.
- Eliminación de `?` en símbolos monetarios.
- Renombres de etiquetas globales (“Colaboradores”, “Ejecuciones de planilla”).

### Criterios de aceptación
- Fechas uniformes en todas las pantallas críticas.
- Moneda mostrada consistentemente.
- Sin textos heredados inconsistentes.

---

## Fase 4 — Reportería y reorganización funcional
**Incluye:** 13, 19, 21  
**Motivo:** Limpieza de módulos RRHH y mejor flujo de consulta.

### Entregables
- Historial de liquidación en Reportes con botón Buscar/filtros.
- Limpieza visual de pantalla Nómina (sin cuadro calendario).
- Nueva página “Total pagado por colaborador”.

### Criterios de aceptación
- Reporte de liquidaciones consultable por filtros y búsqueda explícita.
- Sección de total pagado separada y renombrada.

---

## Fase 5 — Seguridad y mantenimiento UI
**Incluye:** 7, 14, 15, 24  
**Motivo:** Ajustes de calidad final y consistencia administrativa.

### Entregables
- Mensajería de error clara y consistente en usuarios.
- Campo código visible al crear ingreso en mantenimientos.
- Eliminación de acción eliminar en gestión de colaboradores.
- Tabla de roles simplificada (solo nombre).

### Criterios de aceptación
- Flujos administrativos sin acciones peligrosas/no requeridas.
- Formularios de mantenimiento completos.

---

## Orden recomendado de implementación
1. **Fase 1**
2. **Fase 2**
3. **Fase 3**
4. **Fase 4**
5. **Fase 5**

---

## Riesgos y dependencias
- Ajustes de cálculo (9,10) pueden impactar reportes y aguinaldo histórico.
- Cambios de zona horaria (17,18,20) deben centralizarse para no duplicar lógica.
- Cambios de nomenclatura (16,22) requieren revisión de textos en menú, títulos, tablas y exports.

---

## Estrategia de validación por fase
- Pruebas funcionales UI por rol (`Colaborador`, `Director`, `RRHH`, `Admin`).
- Verificación de endpoints afectados.
- Revisión de consistencia entre pantallas espejo (Asistencia vs Reportes).
- Build y smoke tests después de cada fase.

---

## Nota
El punto **8** no venía en la lista original (salta de 7 a 9). Se mantiene la numeración tal como fue solicitada para trazabilidad.
