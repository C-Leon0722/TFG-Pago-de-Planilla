# Implementación: Solicitudes de Permiso por Horas o Días

## Descripción del Cambio
Se agregó la capacidad de crear solicitudes de permiso/licencia con **dos opciones de duración**:
1. **Por días** (opción por defecto)
2. **Por horas** (nueva opción)

## Cambios Realizados

### 1. Backend

#### a. Entidad - `Dominio/Entidades/LeaveRequest.cs`
- Agregado campo: `public decimal? HoursRequested { get; set; }`
- Permite almacenar la cantidad de horas solicitadas (null si es por días)

#### b. DTO - `Aplicacion/DTOs/Employee/LeaveRequested/CreateLeaveRequestDTO.cs`
- Ya tenía: `public decimal? HoursRequested { get; set; }`

#### c. UseCase - `Aplicacion/UseCases/LeaveRequestUseCase.cs`
- Método `RequestPermission()` ya valida:
  - Si es por horas: máximo 8 horas, mismo día
  - Si es por días: valida feriados, solapamientos, vacaciones disponibles
- Almacena `HoursRequested` en la entidad cuando aplica

### 2. Frontend

#### a. DTO - `FrontendTFG/DTOs/LeaveRequests/CreateLeaveRequestDTO.cs`
- Ya tenía: `public decimal? HoursRequested { get; set; }`

#### b. DTO de Listado - `FrontendTFG/DTOs/LeaveRequests/LeaveRequestListItemDTO.cs`
- Agregado campo: `public decimal? HoursRequested { get; set; }`
- Permite mostrar horas en el listado

#### c. Página - `FrontendTFG/Pages/Employee/MisSolicitudes.razor`

**Modelo Interno:**
```csharp
private class LeaveRequestCreateModel
{
    public Guid LeaveTypeUuid { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string DurationType { get; set; } = "DAYS";  // DAYS o HOURS
    public decimal? HoursRequested { get; set; }
    public string Reason { get; set; } = string.Empty;
    public List<CreateLeaveAttachmentDTO> Attachments { get; set; } = new();
}
```

**UI - Formulario:**
- Dropdown "Duración" con opciones: "Por días" / "Por horas"
- **Si "Por días"**: Muestra campos "Fecha inicio" + "Fecha fin"
- **Si "Por horas"**: Muestra campos "Fecha inicio" + "Horas solicitadas" (0.5 - 24 horas)
- Motivo y otros campos comunes

**Validaciones Frontend:**
- **Por días**:
  - Requiere fecha inicio y fecha fin
  - Fecha fin >= fecha inicio
  - No permite fechas pasadas
  - Valida disponibilidad de vacaciones
- **Por horas**:
  - Requiere cantidad > 0 y <= 24
  - Solo requiere fecha de inicio
  - Validaciones básicas

**Tabla de Listado:**
- Columnas: Tipo | Desde | Duración | Motivo | Estado | Creada | Acciones
- Muestra "duración" como:
  - Por días: Rango de fechas (dd/MM/yyyy - dd/MM/yyyy)
  - Por horas: Cantidad de horas (ej: "2.5 h")

### 3. Flujo de Datos

1. **Usuario selecciona opción en dropdown "Duración"**
2. **Frontend renderiza campos correspondientes**
3. **Usuario completa datos y envía**
4. **Frontend valida según tipo**
5. **Envía a API**:
   - Por días: `HoursRequested = null`
   - Por horas: `HoursRequested = valor`
6. **Backend recibe y almacena en BD**
7. **API devuelve listado con `HoursRequested` incluido**
8. **Frontend renderiza tabla con información formateada**

## Configuración de Horas

- **Incremento**: 0.5 horas
- **Mínimo**: 0.5 horas
- **Máximo**: 24 horas
- **Entrada**: Campo numérico con step="0.5"
- **Almacenamiento**: Decimal con 2 decimales máximo

## Notas Importantes

? **Cambios completados:**
- [x] Entidad LeaveRequest tiene HoursRequested
- [x] DTO de creación soporta HoursRequested
- [x] DTO de listado soporta HoursRequested
- [x] UI frontend con selector de duración
- [x] Validaciones dinámicas según tipo
- [x] Envío correcto a API
- [x] Compilación exitosa

?? **Consideraciones:**
- Requiere migración de BD para agregar columna `HoursRequested` a tabla `LeaveRequest`
- Validación de máximo 8 horas en backend para permisos (puede ajustarse)
- Tabla de listado cambia "Hasta" por "Duración" para mayor claridad
- HoursRequested es nullable para compatibilidad con solicitudes existentes

## Testing Recomendado

```
1. ? Crear solicitud por días (vacaciones)
2. ? Crear solicitud por horas (mismo día)
3. ? Validar errores:
   - Horas > 24
   - Horas <= 0
   - Horas en diferentes días
   - Fechas pasadas
4. ? Verificar listado muestra formato correcto
5. ? Verificar BD almacena HoursRequested
6. ? Prueba con diferentes tipos de permisos
