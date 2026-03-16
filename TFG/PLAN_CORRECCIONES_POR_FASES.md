# Plan de correcciones por fases

## Objetivo
Corregir incidencias funcionales y de UX en módulos de **Nómina, Aguinaldo, Liquidación, Mantenimientos, Reportes, Seguridad y Notificaciones**, priorizando estabilidad, reglas de negocio y validaciones críticas.

---

## Fase 1 — Seguridad de sesión y reglas críticas de negocio (alta prioridad)

### Alcance
1. Validar uso real de `Jwt:AccessTokenDurationInSeconds` para que no expire siempre en 15 minutos.
2. Impedir desactivar la cuenta del usuario actualmente autenticado.
3. Liquidación: corregir validación de fecha (hoy y ayer únicamente).
4. Liquidación: resolver error de “fecha incorrecta” cuando se usa fecha válida.

### Entregables
- Emisión de JWT respetando `AccessTokenDurationInSeconds` desde configuración.
- Bloqueo backend/frontend para evitar autodesactivación de cuenta.
- Validación de fecha de liquidación con rango permitido: `DateTime.Today` y `DateTime.Today.AddDays(-1)`.

### Pruebas
- Prueba de login verificando `exp` del token contra configuración.
- Pruebas unitarias/integración de liquidación para fechas: hoy, ayer, y fechas inválidas.
- Prueba funcional de seguridad para autodesactivación.

---

## Fase 2 — Nómina (cálculo y usabilidad)

### Alcance
1. En vista previa de `Nomina.razor`, si ingreso = 0 no calcular deducciones.
2. Evitar salario neto negativo (mínimo 0).
3. Corregir filtro de colaborador en pestaña “Colillas generadas” (actualmente no carga opciones).
4. Cambiar texto “empleado” por “colaborador” en Nómina.

### Entregables
- Reglas de cálculo ajustadas en backend/use case y reflejadas en UI.
- Filtro de colaborador funcional con carga de datos correcta.
- Terminología actualizada en pantalla de nómina.

### Pruebas
- Casos de cálculo con ingreso 0, ingreso bajo y escenarios límite.
- Pruebas de UI para filtro de colillas por colaborador.

---

## Fase 3 — Aguinaldo

### Alcance
1. Cambiar “empleado” por “colaborador”.
2. Eliminar botón “Consultar” sin funcionalidad.
3. Excluir colaboradores cuya fecha de ingreso sea posterior al período del aguinaldo calculado.

### Entregables
- UI limpia sin botón inoperante.
- Filtro/regla de elegibilidad por fecha de ingreso aplicada correctamente.

### Pruebas
- Casos por año de cálculo con ingresos antes/después del período.
- Pruebas de regresión de generación/listado de aguinaldo.

---

## Fase 4 — Mantenimientos y Reportes

### Alcance
1. Mostrar sección/pestaña para crear nuevas deducciones en Mantenimientos.
2. En Feriados, dejar un solo botón “Agregar feriado” (mantener el superior).
3. Reportes de asistencia: agregar filtro por estado.
4. Reporte “Total pagado”: eliminar columna “Cantidad de colillas”.

### Entregables
- UI de mantenimientos corregida y consistente.
- Reportes con filtros y columnas ajustadas según requerimiento.

### Pruebas
- Pruebas funcionales de creación de deducciones.
- Pruebas de interfaz de feriados (sin duplicidad de acciones).
- Pruebas de reportes por estado y validación de columnas.

---

## Fase 5 — Seguridad (gestión de roles en UI) y Notificaciones

### Alcance
1. Quitar tabla de roles del sistema.
2. Agregar filtro por rol (combobox) con roles existentes y opción por defecto “Todos”.
3. Eliminar cuadro de “cantidad de roles del sistema”.
4. Agregar botón para eliminar notificaciones.

### Entregables
- Pantalla de seguridad simplificada y enfocada en filtrado.
- Gestión de notificaciones con acción de eliminación.

### Pruebas
- Pruebas de filtro por rol con “Todos” y roles específicos.
- Pruebas de eliminación de notificaciones (UI + backend si aplica).

---

## Fase 6 — QA integral y cierre

### Alcance
- Pruebas de regresión end-to-end de los módulos impactados.
- Revisión de textos (“colaborador”) en pantallas afectadas.
- Validación de consistencia entre frontend (Blazor) y backend (API).

### Criterios de salida
- Sin errores de compilación.
- Flujos críticos aprobados: login/session, nómina, aguinaldo, liquidación.
- Requerimientos 0 al 16 cubiertos y validados.

---

## Orden sugerido de ejecución
1. **Fase 1** (bloqueantes de seguridad/operación)
2. **Fase 2** y **Fase 3** (cálculo de negocio)
3. **Fase 4** (mantenimientos/reportes)
4. **Fase 5** (seguridad UI/notificaciones)
5. **Fase 6** (QA y cierre)

---

## Nota técnica
Se implementará sin modificar estructura de base de datos, respetando reglas del proyecto y priorizando cambios mínimos por módulo.