# GUÍA DE IMPLEMENTACIÓN - CURRENCY FORMATTER

## ?? Cambios Realizados

### 1. ? CurrencyFormatter Implementado
**Archivo:** `FrontendTFG/Utils/CurrencyFormatter.cs`

Métodos disponibles:
- `FormatCRC(decimal)` ? "¢ 1,234.56"
- `FormatCRCCompact(decimal)` ? "¢1,234.56"
- `FormatCRCTable(decimal)` ? "¢ 1,234.56" (maneja negativos)

### 2. ? ToastService Mejorado
**Archivo:** `FrontendTFG/Services/ToastService.cs`

**Cambio:**
```csharp
// Antes - mensajes genéricos
return Results.BadRequest("error, intentalo mas tarde");

// Ahora - mensajes específicos del servidor
ToastService.Error(result.ErrorMessage);
```

### 3. ? Validación Visual en Formularios
**Archivo:** `FrontendTFG/wwwroot/css/app.css`

**CSS Agregado:**
- `.form-control.is-invalid` ? Borde rojo (2px)
- `.form-select.is-invalid` ? Borde rojo (2px)
- `.invalid-feedback` ? Mensaje de error rojo

### 4. ? Mensaje de Fecha de Ingreso Mejorado
**Archivo:** `FrontendTFG/Pages/RRHH/Empleados.razor`

**Antes:**
```
"La fecha de ingreso no puede ser anterior a la fecha actual"
```

**Ahora:**
```
"La fecha de ingreso debe ser una fecha futura (posterior a hoy)"
```

### 5. ? CurrencyFormatter Agregado a Páginas
- `Empleados.razor` ? Uso de CurrencyFormatter
- `Nomina.razor` ? Uso de CurrencyFormatter
- `Aguinaldo.razor` ? Función `Crc()` ahora usa `CurrencyFormatter.FormatCRC()`
- `Liquidacion.razor` ? Uso de CurrencyFormatter
- `Reportes.razor` ? Uso de CurrencyFormatter

---

## ?? CÓMO USAR EN NUEVAS PÁGINAS

### Paso 1: Agregar Using
```razor
@using FrontendTFG.Utils
```

### Paso 2: Usar CurrencyFormatter en HTML
```html
<!-- Para dinero en tablas -->
<td>@CurrencyFormatter.FormatCRCTable(salario)</td>

<!-- Para dinero en valores normales -->
<p>Salario: @CurrencyFormatter.FormatCRC(baseSalary)</p>

<!-- Para dinero compacto (sin espacios) -->
<span>@CurrencyFormatter.FormatCRCCompact(amount)</span>
```

---

## ?? VALIDACIÓN VISUAL EN FORMULARIOS

### Marcar campo como inválido automáticamente
```razor
<!-- El input se pondrá rojo automáticamente si IsInvalid("FieldName") es true -->
<input class="form-control @(IsInvalid("FieldName") ? "is-invalid" : "")" />

<!-- Mostrar mensaje de error -->
<div class="invalid-feedback">
    Este campo es requerido.
</div>
```

### En el código C#
```csharp
private readonly HashSet<string> _invalidFields = new();

private bool IsInvalid(string fieldKey) => _invalidFields.Contains(fieldKey);

private void ValidateField(string fieldName, string value)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        _invalidFields.Add(fieldName);
        ToastService.Warning("Este campo es requerido");
    }
    else
    {
        _invalidFields.Remove(fieldName);
    }
}
```

---

## ?? ESTILOS CSS DISPONIBLES

### Validación Roja (Inválido)
```css
.form-control.is-invalid     /* Borde rojo de 2px */
.form-select.is-invalid      /* Borde rojo de 2px */
.invalid-feedback            /* Texto rojo de error */
```

### Validación Verde (Válido)
```css
.form-control.is-valid       /* Borde verde de 2px */
.form-select.is-valid        /* Borde verde de 2px */
.valid-feedback              /* Texto verde de validación */
```

---

## ? MEJORAS ENTREGADAS

| Aspecto | Antes | Ahora |
|--------|-------|-------|
| **Formato Dinero** | ?1234.56 | ¢ 1,234.56 |
| **Mensajes Error** | "error, intenta más tarde" | Mensaje específico del servidor |
| **Validación Visual** | Sin feedback visual | Borde rojo/verde en inputs |
| **Mensajes Fecha** | Genérico | "La fecha debe ser futura (posterior a hoy)" |
| **Feedback Usuario** | Mínimo | Claro y descriptivo |

---

## ?? CHECKLIST PARA NUEVAS PÁGINAS

- [ ] Agregar `@using FrontendTFG.Utils` al inicio
- [ ] Reemplazar todas las referencias a `?` con `CurrencyFormatter.FormatCRC()`
- [ ] Agregar clase `is-invalid` a inputs cuando hay errores
- [ ] Mostrar `invalid-feedback` cuando campo es inválido
- [ ] Usar `ToastService.Error(result.ErrorMessage)` en lugar de mensaje genérico
- [ ] Validar en frontend ANTES de enviar al backend
