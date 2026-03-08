# ?? PLAN DE IMPLEMENTACIÓN - LEAVE REQUEST MEJORADO

## ? REQUISITOS A IMPLEMENTAR

### 1. **StartDate y EndDate con datetime2 ? DateOnly** ?
- ? Ya está implementado en modelo LeaveRequest
- ? DTOs usan DateOnly
- ? Necesita validación adicional para horas

### 2. **Vacaciones: Solo en días**
- ? No permitir horas
- ? Solo solicitudes día completo

### 3. **Permisos (Goce/Sin Goce): Horas o Días**
- ? Permitir en horas (mismo día)
- ? Permitir día completo
- ? Nueva propiedad: `HoursRequested` (decimal) en DTO
- ? Validar que si es en horas = mismo día

### 4. **UI Amigable en Modales**
- ? Modal separado para vacaciones (días)
- ? Modal separado para permisos (horas/días)
- ? Modal separado para incapacidad
- ? Validación visual con bootstrap

### 5. **Validaciones Incapacidad**
- ? No dos incapacidades misma fecha (a menos rechazada)
- ? No incapacidad para día siguiente (solo hoy+ en adelante)
- ? Requerir attachments

### 6. **Validación Vacaciones en Feriados**
- ? Verificar tabla Holiday
- ? No permitir si cae en feriado
- ? Mensajes claros

### 7. **Descontar Días Disponibles**
- ? Al aprobar vacaciones
- ? Usar tabla `LeaveBalance` o similar
- ? Actualizar saldo automáticamente

---

## ?? CAMBIOS NECESARIOS POR ARCHIVO

### Backend

#### 1. `LeaveRequestUseCase.cs`
```
? RequestVacations() - Agregar validaciones:
   - Solo días (no horas)
   - No en feriados
   - Validar disponibilidad días
   - Descontar días al aprobar

? RequestPermission() - Nueva función:
   - Permitir horas o días
   - Mismo día si es en horas
   - Validar disponibilidad

? RequestIncapacity() - Actualizar:
   - No dos incapacidades misma fecha
   - No para día siguiente
   - Solo desde hoy en adelante
```

#### 2. `DTOs`
```
? CreateLeaveRequestDTO - Agregar:
   - decimal? HoursRequested (null para día completo)

? CreateLeaveRequestIncapacityDTO - Actualizar:
   - Validación de fecha
```

#### 3. `Endpoints`
```
? LeaveRequestEndpoints - Manejar:
   - Try-catch con mensajes amigables
   - Diferentes endpoints para vacaciones/permisos/incapacidad
   - Validaciones en backend
```

#### 4. `Validaciones en UserFriendlyErrorMessages`
```
? LeaveRequestErrors:
   - VacationsCannot BeInHours
   - PermissionMustBeSameDay (si en horas)
   - HolidayNotAllowed
   - IncapacityDuplicate
   - IncapacityNoNextDay
   - InsufficientVacationDays
```

### Frontend

#### 1. `MisSolicitudes.razor` - Refactorizar:
```
? Crear 3 modales separados:
   - Modal Vacaciones (días)
   - Modal Permisos (horas o días)
   - Modal Incapacidad (con upload)

? Validación visual:
   - Campos con borde rojo si error
   - Mensajes claros bajo campos
   - Confirmación antes de enviar
```

#### 2. `Pages/Employee/MisSolicitudes.razor`
```
? Agregar:
   - Selector tipo de solicitud
   - Tres formularios diferentes
   - Lógica de validación frontend
   - Toast con mensajes server
```

---

## ?? FLUJOS DE VALIDACIÓN

### Vacaciones
```
1. Usuario selecciona "Vacaciones"
2. Modal con:
   - Rango de fechas (DatePicker)
   - Motivo (textarea)
3. Validaciones:
   ? Fecha >= hoy
   ? No feriados
   ? Días disponibles >= días solicitados
   ? No coincide con otra solicitud
4. Enviar
5. Backend aprueba ? Descontar días
```

### Permisos
```
1. Usuario selecciona "Permiso"
2. Selector "¿Con horas o día completo?"
3. Si día completo:
   - DatePicker
4. Si horas:
   - Date + Hora inicio + Hora fin
   - MISMO DÍA solo
5. Backend valida y aprueba
```

### Incapacidad
```
1. Usuario selecciona "Incapacidad"
2. Modal con:
   - Rango de fechas
   - Upload de documento
3. Validaciones:
   ? Solo desde hoy adelante
   ? No para mañana (solo hoy+)
   ? No dos incapacidades misma fecha
   ? Archivo adjunto
4. Enviar
5. Admin aprueba/rechaza
```

---

## ?? ESTADO DE IMPLEMENTACIÓN

| Requisito | Estado | Prioridad |
|-----------|--------|-----------|
| DateOnly trabajando | ? | Alta |
| Vacaciones solo días | ? | Alta |
| Permisos horas/días | ? | Alta |
| UI amigable modales | ? | Media |
| Validar incapacidad | ? | Alta |
| Validar feriados | ? | Alta |
| Descontar días | ? | Alta |

---

**Proceder con implementación en orden de prioridad**
