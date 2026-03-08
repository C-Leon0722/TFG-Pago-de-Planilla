# ? CHECKLIST DE PRUEBAS - HORAS EXTRA

## ?? PRUEBAS FUNCIONALES

### Prueba 1: Solicitud Válida (Última Semana)
**Pasos:**
1. Login como empleado
2. Ir a **Horas Extra**
3. Seleccionar una fecha entre hace 7 días y hoy
4. Ingresar 2 horas
5. Hacer click en **Solicitar**

**Resultado Esperado:**
- [ ] ? Toast verde: "Solicitud registrada exitosamente"
- [ ] ? La solicitud aparece en la tabla "Mis solicitudes"
- [ ] ? Estado = "Pendiente"

---

### Prueba 2: Rechazo - Día sin Asistencia
**Pasos:**
1. Ir a **Horas Extra**
2. Seleccionar un día hace 3 días (asegurase que NO tenga check-in/out)
3. Ingresar 2 horas
4. Hacer click en **Solicitar**

**Resultado Esperado:**
- [ ] ? Toast rojo: "No registras asistencia para ese día..."

---

### Prueba 3: Rechazo - Fecha Futura
**Pasos:**
1. Ir a **Horas Extra**
2. Intentar seleccionar una fecha futura (mañana)
3. Ingresar 2 horas
4. Hacer click en **Solicitar**

**Resultado Esperado:**
- [ ] ? Toast rojo: "Solo puedes solicitar horas extra desde hace una semana hasta hoy"

---

### Prueba 4: Rechazo - Fecha Muy Antigua (>7 días)
**Pasos:**
1. Ir a **Horas Extra**
2. Intentar seleccionar fecha hace más de 7 días
3. Ingresar 2 horas
4. Hacer click en **Solicitar**

**Resultado Esperado:**
- [ ] ? Toast rojo: "Solo puedes solicitar horas extra desde hace una semana hasta hoy"

---

### Prueba 5: Rechazo - Solicitud Duplicada
**Pasos:**
1. Ir a **Horas Extra**
2. Solicitar horas para un día (exitosa)
3. Intentar solicitar nuevamente para el mismo día
4. Hacer click en **Solicitar**

**Resultado Esperado:**
- [ ] ? Toast rojo: "Ya existe una solicitud de horas extra pendiente o aprobada para ese día"

---

### Prueba 6: Validación de Rango de Horas
**Pasos:**
1. Ir a **Horas Extra**
2. Intentar ingresar 0 horas
3. Hacer click en **Solicitar**

**Resultado Esperado:**
- [ ] ? Toast amarillo/advertencia: "Las horas extra deben ser mayores a 0 y máximo 4"

**Pasos:**
1. Ir a **Horas Extra**
2. Intentar ingresar 5 horas
3. Hacer click en **Solicitar**

**Resultado Esperado:**
- [ ] ? Toast amarillo/advertencia: "Las horas extra deben ser mayores a 0 y máximo 4"

---

### Prueba 7: Validación Visual (Campos Inválidos)
**Pasos:**
1. Ir a **Horas Extra**
2. Intentar una acción que falle (ej: sin fecha)
3. Verificar campos

**Resultado Esperado:**
- [ ] ?? Campo con borde rojo si hay error
- [ ] Mensaje de error visible en rojo debajo del campo

---

## ?? VALIDACIÓN DE DATOS

### Verificar Asistencia en BD
**Query SQL:**
```sql
SELECT TOP 10 
    EmployeeUuid,
    WorkDate,
    CheckIn,
    CheckOut,
    HoursWorked,
    Status
FROM Attendance
WHERE EmployeeUuid = 'YOUR_EMPLOYEE_UUID'
ORDER BY WorkDate DESC
```

**Verificar:**
- [ ] ? Existen registros para los últimos 7 días
- [ ] ? Tienen CheckIn y CheckOut
- [ ] ? HoursWorked > 0

---

### Verificar Solicitudes en BD
**Query SQL:**
```sql
SELECT TOP 10
    Uuid,
    EmployeeUuid,
    RequestDate,
    HoursRequested,
    Status,
    CreatedAt
FROM OvertimeRequests
WHERE EmployeeUuid = 'YOUR_EMPLOYEE_UUID'
ORDER BY CreatedAt DESC
```

**Verificar:**
- [ ] ? Nuevas solicitudes aparecen
- [ ] ? Status = "PENDING"
- [ ] ? RequestDate es válida

---

## ?? VALIDACIÓN DE CÓDIGO

### Verificar OvertimeUseCase
- [ ] ? Método `RequestOvertime` tiene validaciones para:
  - [ ] Rango de horas (0 < x <= 4)
  - [ ] Rango de fechas (hace 7 días a hoy)
  - [ ] Existencia de empleado
  - [ ] Existencia de asistencia
  - [ ] Check-in y check-out presentes
  - [ ] Horas trabajadas > 0
  - [ ] No solicitud duplicada

### Verificar OvertimeEndpoints
- [ ] ? POST endpoint tiene try-catch
- [ ] ? Retorna JSON con { success, message }
- [ ] ? Importa UserFriendlyErrorMessages

### Verificar Frontend HorasExtra.razor
- [ ] ? Validación de rango de fechas (7 días atrás)
- [ ] ? Muestra mensajes del servidor
- [ ] ? Campos con clase `is-invalid` si hay error

---

## ?? FLUJO COMPLETO DE PRUEBA

### Escenario: Empleado Solicita Horas Extra

**1. Preparar datos**
- [ ] Empleado existe y está ACTIVE
- [ ] Existe asistencia para hace 3 días
- [ ] Check-in a las 08:00, Check-out a las 17:00 (9 horas)
- [ ] No hay solicitud pendiente para ese día

**2. Ejecutar solicitud**
- [ ] Login como empleado
- [ ] Ir a Horas Extra
- [ ] Seleccionar hace 3 días
- [ ] Ingresar 2 horas
- [ ] Click "Solicitar"

**3. Validar resultado**
- [ ] ? Toast: "Solicitud registrada exitosamente"
- [ ] ? Solicitud aparece en tabla
- [ ] ? BD contiene el nuevo OvertimeRequest

**4. Intentar duplicado**
- [ ] Intentar solicitar de nuevo para mismo día
- [ ] ? Toast: "Ya existe una solicitud..."

---

## ?? RESUMEN

| Prueba | Estado | Notas |
|--------|--------|-------|
| Solicitud válida | ? | Debe crearse exitosamente |
| Sin asistencia | ? | Debe rechazarse |
| Fecha futura | ? | Debe rechazarse |
| Fecha >7 días | ? | Debe rechazarse |
| Duplicado | ? | Debe rechazarse |
| Horas fuera rango | ? | Debe rechazarse |
| Validación visual | ? | Campos con borde rojo |
| Mensajes claros | ? | No genéricos |

---

**Completar pruebas y marcar con ? cuando se valide cada caso**
