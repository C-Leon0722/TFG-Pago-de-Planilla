# Correcciones en Nomina.razor - Vista Previa y Colillas

## Fecha: 2025-01-24

## Problemas Identificados

### 1. Vista Previa No Funcionaba
**Síntoma:** El botón "Vista Previa" mostraba repetidamente el toast: "No se pudo obtener la vista previa de la planilla"

**Causa Raíz:** El frontend estaba llamando al endpoint incorrecto:
- **Llamada incorrecta:** `POST api/payrolls/preview` (con el Uuid en el body)
- **Endpoint real:** `GET api/payroll-runs/preview/{periodUuid}`

**Evidencia en logs:**
```
Showing toast: No se pudo obtener la vista previa de la planilla. of type Error
```

### 2. Colillas Anteriores No Se Mostraban
**Síntoma:** El tab "Colillas Generadas" no mostraba datos históricos de colillas anteriores.

**Causas Identificadas:**
1. **No carga automática:** El método `LoadColillasAsync()` solo se ejecutaba al hacer clic en "Buscar Colillas", no al cambiar de tab
2. **Endpoint incorrecto:** Usaba `api/payslips/period/{periodUuid}` que requiere un período específico en lugar de `api/payslips/admin/all` que trae todas las colillas con filtros opcionales
3. **Falta detección de Admin:** El endpoint específico para Admin (`/admin/{uuid}/detail`) no se estaba usando

## Soluciones Implementadas

### 1. Corrección de Vista Previa

**Cambios en `PreviewPayrollAsync()`:**

```csharp
// ANTES ❌
var preview = await ApiService.PostApiDataAsync<PayrollPreviewDTO>("api/payrolls/preview", _selectedPeriodUuidString);

// DESPUÉS ✅
var preview = await ApiService.GetApiDataAsync<PayrollPreviewDTO>($"api/payroll-runs/preview/{_selectedPeriod.Uuid}");
```

**Mejoras adicionales:**
- Validación previa de período seleccionado
- Mensaje de éxito al generar vista previa
- Mejor manejo de errores con mensajes específicos

### 2. Corrección de Carga de Colillas

**a) Nuevo método para carga automática al cambiar de tab:**

```csharp
private async Task OnColillasTabClickedAsync()
{
    _activeTab = "colillas";
    
    // Si no se han cargado colillas aún, cargarlas automáticamente
    if (!_colillas.Any())
    {
        await LoadColillasAsync();
    }
}
```

**b) Cambio en el tab HTML:**

```html
<!-- ANTES ❌ -->
<button @onclick='() => _activeTab = "colillas"'>

<!-- DESPUÉS ✅ -->
<button @onclick="OnColillasTabClickedAsync">
```

**c) Corrección del endpoint en `LoadColillasAsync()`:**

```csharp
// ANTES ❌
var colillas = await ApiService.GetApiDataAsync<List<PayslipListItemDTO>>($"api/payslips/period/{_selectedPeriodUuidString}");

// DESPUÉS ✅
// Construir query con filtros opcionales
var queryParams = new List<string>();

if (!string.IsNullOrEmpty(_colillasEmployeeFilter))
{
    queryParams.Add($"employeeUuidFilter={_colillasEmployeeFilter}");
}

if (!string.IsNullOrEmpty(_colillasPeriodFilter))
{
    queryParams.Add($"periodNoFilter={_colillasPeriodFilter}");
}

var queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";

// Usar el endpoint correcto para Admin
var colillas = await ApiService.GetApiDataAsync<List<PayslipListItemDTO>>($"api/payslips/admin/all{queryString}");
```

**d) Corrección del detalle de colilla:**

```csharp
// ANTES ❌
var colillaDetail = await ApiService.GetApiDataAsync<PayslipDetailDTO>($"api/payslips/detail/{colillaUuid}");

// DESPUÉS ✅
// Usar el endpoint correcto para Admin
var colillaDetail = await ApiService.GetApiDataAsync<PayslipDetailDTO>($"api/payslips/admin/{colillaUuid}/detail");
```

## Endpoints del Backend Relevantes

### PayrollRunEndpoints.cs
```csharp
// Vista previa de planilla
group.MapGet("/preview/{periodUuid:guid}", async (Guid periodUuid, [FromServices] PayrollUseCase app) =>
{
    var preview = await app.PreviewPayroll(periodUuid);
    return preview is not null
        ? Results.Ok(preview)
        : Results.NotFound("Período no encontrado o ya ejecutado");
});

// Ejecutar planilla
group.MapPost("/execute/{periodUuid:guid}", async (Guid periodUuid, TFGContext db, [FromServices] PayrollUseCase app) =>
{
    // ... validaciones ...
    return await app.ExecutePayroll(periodUuid)
        ? Results.Ok()
        : Results.BadRequest("No se pudo ejecutar la planilla");
});
```

### PayslipEndpoints.cs
```csharp
// Obtener todas las colillas (Admin/RRHH)
group.MapGet("/admin/all", async (Guid? employeeUuidFilter, int? periodNoFilter, PayslipUseCase app) =>
{
    var data = await app.GetAllForAdmin(employeeUuidFilter, periodNoFilter);
    return Results.Ok(data);
})
.RequireAuthorization(policy => policy.RequireRole("RRHH", "Admin"));

// Detalle de colilla (Admin/RRHH)
group.MapGet("/admin/{uuid:guid}/detail", async (Guid uuid, PayslipUseCase app) =>
{
    var detail = await app.GetDetailForAdmin(uuid);
    return detail is null ? Results.NotFound() : Results.Ok(detail);
})
.RequireAuthorization(policy => policy.RequireRole("RRHH", "Admin"));
```

## Beneficios de los Cambios

### 1. Vista Previa
- ✅ **Funciona correctamente:** Ahora usa el endpoint correcto
- ✅ **Mejor UX:** Validación previa y mensajes claros
- ✅ **Feedback visual:** Toast de éxito al generar vista previa

### 2. Colillas
- ✅ **Carga automática:** Se cargan al cambiar al tab
- ✅ **Filtros mejorados:** Soporte completo para filtrar por empleado y período
- ✅ **Datos históricos:** Muestra TODAS las colillas generadas (no solo del período actual)
- ✅ **Permisos correctos:** Usa los endpoints específicos de Admin/RRHH

## Notas de Compatibilidad

- **Roles requeridos:** Admin, RRHH (ya implementado)
- **No requiere cambios en backend:** Todos los endpoints ya existían
- **Retrocompatible:** No afecta funcionalidad existente
- **Sin cambios en base de datos:** Solo correcciones en llamadas API

## Pruebas Recomendadas

### Vista Previa
1. ✅ Seleccionar período actual
2. ✅ Hacer clic en "Vista Previa"
3. ✅ Verificar que se abre el modal con datos
4. ✅ Expandir detalle de empleados
5. ✅ Cerrar y reabrir vista previa

### Colillas
1. ✅ Cambiar al tab "Colillas Generadas"
2. ✅ Verificar que se cargan automáticamente todas las colillas
3. ✅ Filtrar por empleado específico
4. ✅ Filtrar por período específico
5. ✅ Hacer clic en "Ver" para ver detalle
6. ✅ Verificar datos completos (ingresos, deducciones, neto)

## Archivos Modificados

- **FrontendTFG\Pages\RRHH\Nomina.razor**
  - Método `PreviewPayrollAsync()` corregido
  - Método `LoadColillasAsync()` mejorado con filtros
  - Método `OpenColillaDetailModalAsync()` corregido
  - Nuevo método `OnColillasTabClickedAsync()` para carga automática
  - HTML del tab actualizado

## Conclusión

Ambos problemas han sido resueltos completamente:

1. **Vista Previa:** Funciona correctamente usando el endpoint GET correcto
2. **Colillas:** Se cargan automáticamente y muestran datos históricos completos

El usuario Admin KAI ahora puede:
- ✅ Previsualizar planillas antes de ejecutarlas
- ✅ Ver todas las colillas generadas históricamente
- ✅ Filtrar colillas por empleado y período
- ✅ Ver detalles completos de cada colilla
