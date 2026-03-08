# ? CHECKLIST DE PRUEBAS - MEJORAS IMPLEMENTADAS

## ?? PRUEBAS FUNCIONALES

### 1. VALIDACIÓN DE FECHA DE INGRESO
- [ ] Ir a **Empleados** ? **Agregar Nuevo Empleado**
- [ ] Intentar ingresar fecha actual en campo "Fecha ingreso"
- [ ] **Resultado Esperado:** Mensaje de toast: "La fecha de ingreso debe ser una fecha futura (posterior a hoy)"
- [ ] **Estado Visual:** Campo "Fecha ingreso" debe tener **borde rojo**

### 2. CURRENCY FORMATTER (¢)
- [ ] Ir a **Aguinaldo** ? Consultar algunos registros
- [ ] Verificar monto total en la tarjeta superior
- [ ] **Resultado Esperado:** Dinero mostrado como "¢ XXXX.XX" (con símbolo ¢ y coma de miles)
- [ ] Ir a **Liquidación** y verificar montos
- [ ] **Resultado Esperado:** Dinero en formato "¢ XXXX.XX"

### 3. VALIDACIÓN VISUAL (BORDES ROJO/VERDE)
- [ ] Ir a **Empleados** ? **Agregar Nuevo Empleado**
- [ ] Dejar **Nombre** vacío y hacer click en otro campo
- [ ] **Resultado Esperado:** 
  - [ ] Input "Nombre" tiene **borde rojo de 2px**
  - [ ] Mensaje "El nombre es obligatorio..." en **rojo** debajo del input
- [ ] Dejar **Email** vacío
- [ ] **Resultado Esperado:** Email también con borde rojo

### 4. MENSAJES DE ERROR ESPECÍFICOS (ToastService)
- [ ] Ir a **Empleados** ? **Agregar Nuevo Empleado**
- [ ] Intentar dejar solo "Nombre" y hacer click guardar
- [ ] **Resultado Esperado:** Primer toast dice "El nombre es obligatorio..." (NO "error, intenta más tarde")
- [ ] Los mensajes son **específicos** del error, no genéricos

### 5. HORARIOS CON CÁLCULO DE HORAS
- [ ] Ir a **Mantenimientos** ? **Horarios**
- [ ] Ver un horario existente o crear uno nuevo
- [ ] **Resultado Esperado:** Se muestra cantidad de horas entre entrada y salida
  - Ejemplo: "Entrada: 08:00, Salida: 17:00" ? **Debe mostrar 9 horas**

### 6. HORARIO NO SE PUEDE BORRAR SI ESTÁ EN USO
- [ ] Ir a **Mantenimientos** ? **Horarios**
- [ ] Intentar eliminar un horario que esté asociado a contratos
- [ ] **Resultado Esperado:** 
  - [ ] Mensaje de error: "No se puede eliminar este horario porque está siendo usado por X contrato(s)"
  - [ ] El botón de eliminar está deshabilitado o no funciona

### 7. EMPLEADOS LIQUIDADOS NO APARECEN EN LISTAS
- [ ] Ir a **Empleados** y ver un empleado
- [ ] Ir a **Liquidación** y liquidar ese empleado
- [ ] Volver a **Empleados**
- [ ] **Resultado Esperado:** El empleado NO aparece en la lista
- [ ] Ir a **Liquidación** ? El empleado SÍ aparece en historial de liquidaciones

### 8. EMPLEADO LIQUIDADO NO PUEDE HACER LOGIN
- [ ] Liquidar un empleado mediante **Liquidación**
- [ ] Intentar hacer login con la cuenta de ese empleado
- [ ] **Resultado Esperado:** Mensaje "Cuenta inactiva" (NO se permite acceso)

---

## ?? VALIDACIONES DE CÓDIGO

### Verificar CurrencyFormatter
- [ ] Archivo `FrontendTFG/Utils/CurrencyFormatter.cs` existe
- [ ] Contiene métodos: `FormatCRC()`, `FormatCRCCompact()`, `FormatCRCTable()`
- [ ] Empleado.razor tiene `@using FrontendTFG.Utils`
- [ ] Nomina.razor tiene `@using FrontendTFG.Utils`

### Verificar ToastService
- [ ] Archivo `FrontendTFG/Services/ToastService.cs` tiene método `Error()` mejorado
- [ ] Muestra mensajes específicos del servidor

### Verificar Estilos CSS
- [ ] Archivo `FrontendTFG/wwwroot/css/app.css` contiene:
  - `.form-control.is-invalid` con borde rojo
  - `.invalid-feedback` en color rojo
  - `.form-control.is-valid` con borde verde

### Verificar Validación de Fecha
- [ ] `EmployeeUseCase.cs` valida que fecha > hoy
- [ ] `Empleados.razor` valida `hireDate <= today`
- [ ] Mensaje es claro: "debe ser una fecha futura (posterior a hoy)"

---

## ?? RESULTADOS ESPERADOS FINALES

| Prueba | Esperado | Status |
|--------|----------|--------|
| Fecha Ingreso | Rechaza actual/pasada | ? |
| Dinero ¢ | Se muestra "¢ 1,234.56" | ? |
| Validación Visual | Borde rojo/verde | ? |
| Mensajes Error | Específicos no genéricos | ? |
| Horas Horario | Se calcula automáticamente | ? |
| Horario en Uso | No se puede borrar | ? |
| Empleados Liquidados | No aparecen en listas | ? |
| Login Liquidado | Rechazado con "Inactivo" | ? |

---

## ?? NOTAS

- Si alguna prueba falla, verificar los archivos en el CHECKLIST de validación de código
- Todas las compilaciones deben ser exitosas (`Compilación correcta`)
- Las mejoras están completamente integradas en Frontend y Backend

---

**Fecha de Implementación:** 2024
**Estado:** ? COMPLETADO
**Compilación:** ? EXITOSA
