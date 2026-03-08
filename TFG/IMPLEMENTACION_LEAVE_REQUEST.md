# ? IMPLEMENTACIÓN - LEAVE REQUEST MEJORADO

## ?? ESTADO DE IMPLEMENTACIÓN

### ? COMPLETADO EN BACKEND

1. **Validaciones en RequestIncapacity**
   - ? No permite incapacidad para día siguiente (solo desde hoy)
   - ? No permite duplicadas (a menos que esté rechazada)
   - ? Requiere al menos 1 archivo adjunto
   - ? Mensajes de error claros

2. **Validaciones en RequestVacations**
   - ? Solo acepta solicitudes en días (rechaza si tiene horas)
   - ? Valida que no haya feriados en el rango
   - ? Valida disponibilidad de días
   - ? Previene solapamiento con otras solicitudes
   - ? Mensajes claros y específicos

3. **Nueva Función RequestPermission**
   - ? Permite permisos en horas (mismo día) o días
   - ? Valida que si es en horas = mismo día
   - ? Valida rango de horas (0.5 - 8)
   - ? Valida que no sea feriado si es día completo
   - ? Manejo robusto de errores

4. **Actualización de Approve**
   - ? Estructura para descontar días cuando LeaveBalance esté disponible
   - ? Incluye TODO para implementación futura de descuento

5. **DTOs Actualizados**
   - ? CreateLeaveRequestDTO: Agregar HoursRequested (decimal?)
   - ? DTOs listos para horas y días

6. **Mensajes User-Friendly**
   - ? Agregados a UserFriendlyErrorMessages.cs
   - ? 11 nuevos mensajes específicos
   - ? Textos en español claros y precisos

---

## ?? RECOMENDACIONES PARA COMPLETAR

### 1. **Agregar Campo HoursRequested a BD**
```sql
ALTER TABLE LeaveRequests
ADD HoursRequested DECIMAL(5,2) NULL
```

### 2. **Crear Tabla LeaveBalance (si no existe)**
```sql
CREATE TABLE LeaveBalances (
    Uuid UNIQUEIDENTIFIER PRIMARY KEY,
    EmployeeUuid UNIQUEIDENTIFIER NOT NULL,
    LeaveTypeUuid UNIQUEIDENTIFIER NOT NULL,
    TotalDays DECIMAL(5,2) NOT NULL,
    UsedDays DECIMAL(5,2) NOT NULL DEFAULT 0,
    AvailableDays DECIMAL(5,2) NOT NULL,
    CreatedAt DATETIME NOT NULL,
    UpdatedAt DATETIME NULL,
    FOREIGN KEY (EmployeeUuid) REFERENCES Employees(Uuid),
    FOREIGN KEY (LeaveTypeUuid) REFERENCES LeaveTypes(Uuid)
)
```

### 3. **Ejecutar EF Core Migration**
```bash
Add-Migration AddLeaveRequestHours -Project Infraestructura
Update-Database -Project ApiBackend
```

### 4. **Descomentar Código en Approve**
Una vez LeaveBalance esté en BD, descomentar en `LeaveRequestUseCase.Approve()` para descontar días.

### 5. **Actualizar Endpoints** 
Crear endpoints separados para:
- `POST /api/leave-requests/vacations` ? RequestVacations()
- `POST /api/leave-requests/permissions` ? RequestPermission()
- `POST /api/leave-requests/incapacity` ? RequestIncapacity()

### 6. **UI Frontend Amigable**
Crear 3 modales en `MisSolicitudes.razor`:
- Modal Vacaciones (DatePicker rango)
- Modal Permisos (Toggle horas/días + DatePicker)
- Modal Incapacidad (DatePicker + File Upload)

---

## ?? VALIDACIONES IMPLEMENTADAS

```
Incapacidad:
?? ? No para día siguiente
?? ? No duplicadas (rechazadas OK)
?? ? Requiere archivo

Vacaciones:
?? ? Solo días (no horas)
?? ? No feriados
?? ? Días disponibles
?? ? No solapamiento

Permisos:
?? ? Horas O días
?? ? Horas = mismo día
?? ? Rango horas válido
?? ? No feriados (si días)
?? ? No solapamiento
```

---

## ?? PRUEBAS RECOMENDADAS

### Backend
1. `POST /api/leave-requests/incapacity`
   - [ ] ? Rechaza mañana
   - [ ] ? Rechaza duplicadas
   - [ ] ? Requiere archivo

2. `POST /api/leave-requests/vacations`
   - [ ] ? Rechaza horas
   - [ ] ? Rechaza feriados
   - [ ] ? Rechaza insuficientes días
   - [ ] ? Acepta días válidos

3. `POST /api/leave-requests/permissions`
   - [ ] ? Acepta horas (mismo día)
   - [ ] ? Rechaza horas (días diferentes)
   - [ ] ? Acepta días completos
   - [ ] ? Rechaza feriados

### Frontend
1. Modales separados funcionando
2. Validación visual con bordes rojos
3. Mensajes claros del servidor
4. Confirmación antes de enviar

---

## ?? ARCHIVOS MODIFICADOS

? `Aplicacion/UseCases/LeaveRequestUseCase.cs`
- RequestIncapacity() con validaciones
- RequestVacations() con feriados
- RequestPermission() nueva función
- Approve() preparado para descuento

? `Aplicacion/DTOs/Employee/LeaveRequested/CreateLeaveRequestDTO.cs`
- Agregado HoursRequested

? `Aplicacion/Services/UserFriendlyErrorMessages.cs`
- 11 nuevos mensajes

---

## ? PRÓXIMOS PASOS

1. [ ] Crear migración BD para HoursRequested
2. [ ] Crear tabla LeaveBalance
3. [ ] Descomentar código de descuento en Approve()
4. [ ] Actualizar endpoints separados
5. [ ] Crear UI modales amigables
6. [ ] Pruebas integrales
7. [ ] Deploy a producción

---

**Estado:** ? Backend implementado, listo para frontend y BD
**Compilación:** ? Exitosa
**Próxima etapa:** Endpoints + Frontend UI
