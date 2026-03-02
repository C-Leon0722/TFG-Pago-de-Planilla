# ?? GUÍA DE PRUEBAS DEL SISTEMA

## Sistema de Gestión de Nómina y Personal - TFG

**Objetivo**: Validar el funcionamiento completo del sistema según requisitos funcionales.

---

## ?? TABLA DE CONTENIDOS

1. [Preparación del Ambiente](#preparación-del-ambiente)
2. [Pruebas de Autenticación](#pruebas-de-autenticación)
3. [Pruebas por Módulo](#pruebas-por-módulo)
4. [Pruebas de Seguridad](#pruebas-de-seguridad)
5. [Pruebas de Validación](#pruebas-de-validación)
6. [Pruebas de Performance](#pruebas-de-performance)
7. [Checklist Final](#checklist-final)

---

## ?? PREPARACIÓN DEL AMBIENTE

### **Requisitos Previos**

- [ ] .NET 10 SDK instalado
- [ ] SQL Server (Express+ o superior)
- [ ] Git configurado
- [ ] Visual Studio 2022 o Visual Studio Code
- [ ] Node.js (opcional, para herramientas complementarias)

### **Pasos de Setup**

```bash
# 1. Clonar repositorio
git clone https://github.com/C-Leon0722/TFG-Pago-de-Planilla.git
cd TFG-Pago-de-Planilla

# 2. Restaurar dependencias
dotnet restore

# 3. Compilar
dotnet build

# 4. Ejecutar migraciones (si es necesario)
dotnet ef database update --project Infrastructura

# 5. Ejecutar backend
cd ApiBackend
dotnet run

# 6. En otra terminal, ejecutar frontend
cd FrontendTFG
dotnet run
```

**URLs de Acceso:**
- Frontend: `https://localhost:5001`
- Backend: `https://localhost:7000`
- API Docs: `https://localhost:7000/scalar`

---

## ?? PRUEBAS DE AUTENTICACIÓN

### **Test 1: Login Exitoso**

**Precondiciones:**
- Aplicación ejecutándose
- Usuario existe en base de datos

**Pasos:**
1. Navegar a `https://localhost:5001`
2. Ingresar credenciales válidas:
   ```
   Usuario: admin@empresa.com
   Contraseña: Admin123!
   ```
3. Hacer clic en "Ingresar"

**Resultado Esperado:**
- ? Redirección a dashboard
- ? Token JWT almacenado en SessionStorage
- ? Menú actualizado según rol
- ? Usuario autenticado visible en navbar

**Test Status:** [ ] Pasado [ ] Fallido

---

### **Test 2: Login Fallido (Credenciales Inválidas)**

**Pasos:**
1. Ir a login
2. Ingresar credenciales incorrectas
3. Hacer clic en "Ingresar"

**Resultado Esperado:**
- ? Mensaje de error visible
- ? Usuario no autenticado
- ? No hay redirección

**Test Status:** [ ] Pasado [ ] Fallido

---

### **Test 3: Logout**

**Pasos:**
1. Estar autenticado
2. Hacer clic en el ícono de usuario (arriba derecha)
3. Seleccionar "Cerrar Sesión"

**Resultado Esperado:**
- ? Sesión limpiada
- ? Redirección a login
- ? SessionStorage vacío
- ? Token eliminado

**Test Status:** [ ] Pasado [ ] Fallido

---

### **Test 4: Refresh Token Automático**

**Pasos:**
1. Autenticarse
2. Dejar la sesión abierta más de 15 minutos (tiempo de expiración del JWT)
3. Realizar una acción (ej: cambiar de página)

**Resultado Esperado:**
- ? Token renovado automáticamente
- ? Sesión sigue activa
- ? No hay redirección a login

**Test Status:** [ ] Pasado [ ] Fallido

---

## ?? PRUEBAS POR MÓDULO

### **MÓDULO 1: MIS SOLICITUDES (Colaborador)**

#### **Test 1.1: Crear Solicitud de Vacaciones**

**Pasos:**
1. Autenticarse como Colaborador
2. Navegar a `/mis-solicitudes`
3. Hacer clic en "Nueva Solicitud"
4. Completar:
   - Tipo: Vacaciones
   - Desde: Hoy + 3 días
   - Hasta: Hoy + 7 días
   - Motivo: "Descanso personal"
5. Hacer clic en "Crear solicitud"

**Resultado Esperado:**
- ? Solicitud creada exitosamente
- ? Mensaje de confirmación visible
- ? Solicitud aparece en la tabla
- ? Estado: "Pendiente"

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 1.2: Validación Cutoff 24h**

**Pasos:**
1. Crear solicitud con fecha de inicio = Hoy
2. Intentar crear

**Resultado Esperado:**
- ? Error: "Debe solicitarse con mínimo 24 horas de anticipación"
- ? Solicitud NO se crea

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 1.3: Eliminar Solicitud Pendiente**

**Pasos:**
1. Tener solicitud en estado "Pendiente"
2. Hacer clic en "Eliminar"
3. Confirmar eliminación

**Resultado Esperado:**
- ? Modal de confirmación aparece
- ? Solicitud se elimina
- ? No aparece más en tabla

**Test Status:** [ ] Pasado [ ] Fallido

---

### **MÓDULO 2: APROBACIONES (Director)**

#### **Test 2.1: Aprobar Solicitud**

**Pasos:**
1. Autenticarse como Director
2. Navegar a `/aprobaciones`
3. Ver solicitudes pendientes
4. Hacer clic en "Aprobar"
5. Confirmar

**Resultado Esperado:**
- ? Solicitud cambia a "Aprobada"
- ? Colaborador recibe notificación
- ? Aparece en historial

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 2.2: Rechazar Solicitud**

**Pasos:**
1. Tener solicitud pendiente
2. Hacer clic en "Rechazar"
3. Confirmar

**Resultado Esperado:**
- ? Solicitud cambia a "Rechazada"
- ? Colaborador notificado
- ? Aparece motivo/observación (si se capturó)

**Test Status:** [ ] Pasado [ ] Fallido

---

### **MÓDULO 3: MIS COLILLAS (Colaborador)**

#### **Test 3.1: Ver Listado de Colillas**

**Pasos:**
1. Autenticarse como Colaborador
2. Navegar a `/mis-colillas`

**Resultado Esperado:**
- ? Tabla de colillas visible
- ? Columnas: Período, Salario, Deducciones, Neto, Acciones
- ? Filtros funcionan

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 3.2: Descargar Colilla PDF**

**Pasos:**
1. Estar en `/mis-colillas`
2. Hacer clic en "Descargar" de una colilla

**Resultado Esperado:**
- ? PDF se descarga
- ? Nombre: `Colilla_[Periodo]_[Empleado].pdf`
- ? Contiene:
  - Datos del empleado
  - Período de pago
  - Detalles de ingresos
  - Detalles de deducciones
  - Neto a recibir

**Test Status:** [ ] Pasado [ ] Fallido

---

### **MÓDULO 4: ASISTENCIA**

#### **Test 4.1: Check-in Colaborador**

**Pasos:**
1. Autenticarse como Colaborador
2. Navegar a `/asistencia`
3. Hacer clic en "Check-in"

**Resultado Esperado:**
- ? Entrada registrada
- ? Hora visible en tabla
- ? Botón cambia a "Check-out"
- ? Validación: solo 15 min antes de hora programada

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 4.2: Check-out Colaborador**

**Pasos:**
1. Haber hecho check-in
2. Hacer clic en "Check-out"

**Resultado Esperado:**
- ? Salida registrada
- ? Horas trabajadas calculadas
- ? Aparece en historial diario

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 4.3: Asistencia de Equipo (Director)**

**Pasos:**
1. Autenticarse como Director
2. Navegar a `/asistencia-equipo`

**Resultado Esperado:**
- ? Tabla con colaboradores
- ? Botones para check-in/out por empleado
- ? Director puede registrar asistencia del equipo

**Test Status:** [ ] Pasado [ ] Fallido

---

### **MÓDULO 5: NÓMINA (RRHH)**

#### **Test 5.1: Ejecutar Planilla**

**Pasos:**
1. Autenticarse como RRHH
2. Navegar a `/nomina`
3. Seleccionar período
4. Hacer clic en "Ejecutar Planilla"

**Resultado Esperado:**
- ? Planilla procesada
- ? Período marca como "Ejecutada"
- ? Colillas generadas para todos
- ? Mensaje de confirmación

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 5.2: Consultar Corridas de Período**

**Pasos:**
1. Estar en `/nomina`
2. Seleccionar período
3. Ver corridas históricas

**Resultado Esperado:**
- ? Tabla con fechas de ejecución
- ? Detalles: fecha, usuario, estado
- ? Filtros funcionales

**Test Status:** [ ] Pasado [ ] Fallido

---

### **MÓDULO 6: AGUINALDO (RRHH)**

#### **Test 6.1: Calcular Aguinaldo**

**Pasos:**
1. Ir a `/aguinaldo`
2. Seleccionar año
3. Ver empleados con saldos calculados

**Resultado Esperado:**
- ? Tabla con:
  - Empleado
  - Salario promedio
  - Meses trabajados
  - Monto aguinaldo
  - Estado (Pendiente/Pagado)

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 6.2: Marcar Aguinaldo como Pagado**

**Pasos:**
1. Tener aguinaldo pendiente
2. Hacer clic en "Pagar"
3. Confirmar

**Resultado Esperado:**
- ? Estado cambia a "Pagado"
- ? Fecha de pago registrada
- ? Notificación al colaborador

**Test Status:** [ ] Pasado [ ] Fallido

---

### **MÓDULO 7: LIQUIDACIÓN (RRHH)**

#### **Test 7.1: Crear Liquidación**

**Pasos:**
1. Ir a `/liquidacion`
2. Seleccionar empleado
3. Ingresar fecha de salida
4. Hacer clic en "Calcular"

**Resultado Esperado:**
- ? Se muestra desglose:
  - Preaviso (si aplica)
  - Vacaciones no usadas
  - Cesantía
  - Total
- ? Validaciones aplicadas (según CR)

**Test Status:** [ ] Pasado [ ] Fallido

---

### **MÓDULO 8: MANTENIMIENTOS (RRHH)**

#### **Test 8.1: Ver Catálogos**

**Pasos:**
1. Ir a `/mantenimientos`
2. Seleccionar cada tab:
   - Deducciones
   - Ingresos
   - Departamentos
   - Puestos
   - Tipos de Permisos

**Resultado Esperado:**
- ? Cada catálogo carga datos
- ? Tabla con columnas relevantes
- ? Búsqueda/filtros funcionan

**Test Status:** [ ] Pasado [ ] Fallido

---

### **MÓDULO 9: REPORTES (RRHH)**

#### **Test 9.1: Generar Reporte de Asistencia**

**Pasos:**
1. Ir a `/reportes`
2. Seleccionar tab "Asistencia"
3. Ingresar fechas
4. Hacer clic en "Descargar CSV"

**Resultado Esperado:**
- ? CSV descargado
- ? Contiene: Empleado, Depto, Fecha, Entrada, Salida, Horas
- ? Datos correctos

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 9.2: Generar Reporte de Solicitudes**

**Pasos:**
1. Tab "Solicitudes"
2. Filtrar por estado (opcional)
3. Descargar CSV

**Resultado Esperado:**
- ? CSV con: Empleado, Tipo, Desde, Hasta, Estado, Creada
- ? Datos exportados correctamente

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 9.3: Generar Reporte de Nómina**

**Pasos:**
1. Tab "Nómina"
2. Descargar CSV

**Resultado Esperado:**
- ? CSV con resumen de períodos
- ? Totales: Empleados, Ingresos Brutos, Deducciones, Neto

**Test Status:** [ ] Pasado [ ] Fallido

---

### **MÓDULO 10: SEGURIDAD (RRHH)**

#### **Test 10.1: Ver Cuentas**

**Pasos:**
1. Ir a `/seguridad`
2. Ver tabla de cuentas

**Resultado Esperado:**
- ? Lista de usuarios
- ? Columnas: Nombre, Rol, Estado, Creada, Actualizada
- ? Filtros: Búsqueda, Estado

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 10.2: Desactivar Cuenta**

**Pasos:**
1. Seleccionar usuario activo
2. Hacer clic en "Desactivar"
3. Confirmar

**Resultado Esperado:**
- ? Estado cambia a "Inactiva"
- ? Usuario no puede autenticarse
- ? Audit trail registrado

**Test Status:** [ ] Pasado [ ] Fallido

---

#### **Test 10.3: Activar Cuenta**

**Pasos:**
1. Seleccionar usuario inactivo
2. Hacer clic en "Activar"
3. Confirmar

**Resultado Esperado:**
- ? Estado cambia a "Activa"
- ? Usuario puede autenticarse nuevamente

**Test Status:** [ ] Pasado [ ] Fallido

---

## ?? PRUEBAS DE SEGURIDAD

### **Test 1: Inyección SQL**

**Pasos:**
1. En formularios, intentar SQL injection:
   ```
   ' OR '1'='1
   '; DROP TABLE Users; --
   ```

**Resultado Esperado:**
- ? Entrada sanitizada
- ? Parametrized queries usadas
- ? No hay ejecución de SQL

**Test Status:** [ ] Pasado [ ] Fallido

---

### **Test 2: XSS (Cross-Site Scripting)**

**Pasos:**
1. En campos de texto, intentar:
   ```
   <script>alert('XSS')</script>
   <img src=x onerror="alert('XSS')">
   ```

**Resultado Esperado:**
- ? Scripts bloqueados
- ? HTML escapado
- ? Sin ejecución de JS malicioso

**Test Status:** [ ] Pasado [ ] Fallido

---

### **Test 3: Acceso No Autorizado**

**Pasos:**
1. Autenticarse como Colaborador
2. Intentar acceder directamente a:
   - `/nomina` (requiere RRHH)
   - `/seguridad` (requiere RRHH)
   - `/aprobaciones` (requiere Director)

**Resultado Esperado:**
- ? Redirección a dashboard
- ? Mensaje de acceso denegado
- ? Registro en audit log

**Test Status:** [ ] Pasado [ ] Fallido

---

### **Test 4: Token Expirado**

**Pasos:**
1. Obtener token JWT
2. Esperar a que expire (sin refresh)
3. Hacer request a API

**Resultado Esperado:**
- ? Respuesta 401 (Unauthorized)
- ? Cliente redirige a login
- ? Sesión limpiada

**Test Status:** [ ] Pasado [ ] Fallido

---

## ? PRUEBAS DE VALIDACIÓN

### **Test 1: Validación de Cutoff 24h en Nómina**

**Pasos:**
1. Intentar ejecutar nómina después del cutoff
2. Ver endpoint: `POST /api/validation/payroll-execution`

**Resultado Esperado:**
- ? Error: "Ha pasado el cutoff"
- ? Ejecución bloqueada

**Test Status:** [ ] Pasado [ ] Fallido

---

### **Test 2: Validación de Saldo de Días**

**Pasos:**
1. Colaborador con 5 días disponibles
2. Solicitar 10 días de vacaciones

**Resultado Esperado:**
- ? Error: "Saldo insuficiente"
- ? Solicitud no se crea

**Test Status:** [ ] Pasado [ ] Fallido

---

### **Test 3: Validación de Superposición**

**Pasos:**
1. Crear solicitud: 15-20 de un mes
2. Intentar crear otra: 18-22 del mismo mes

**Resultado Esperado:**
- ? Error si ambas están aprobadas
- ? Validación de no superposición activa

**Test Status:** [ ] Pasado [ ] Fallido

---

## ?? PRUEBAS DE PERFORMANCE

### **Test 1: Tiempo de Respuesta API**

**Herramienta:** Postman o curl

```bash
curl -w "@curl-format.txt" -o /dev/null -s https://localhost:7000/api/employees

# Resultado esperado: < 200ms
```

**Test Status:** [ ] Pasado [ ] Fallido

---

### **Test 2: Carga de Página Principal**

**Herramienta:** Chrome DevTools (F12)

**Pasos:**
1. Abrir Console > Network
2. Cargar `/dashboard`
3. Verificar tiempos de carga

**Resultado Esperado:**
- ? DOMContentLoaded: < 2s
- ? Load completo: < 3s

**Test Status:** [ ] Pasado [ ] Fallido

---

### **Test 3: Número Concurrente de Usuarios**

**Herramienta:** Apache JMeter o Artillery

```bash
# Simular 10 usuarios simultáneos
artillery quick -c 10 -d 60 https://localhost:7000/api/employees

# Resultado esperado: < 5% error rate
```

**Test Status:** [ ] Pasado [ ] Fallido

---

## ? CHECKLIST FINAL

### **Funcionalidad**
- [ ] Todos los módulos principales funcionan
- [ ] CRUD operacional (Create, Read, Update, Delete)
- [ ] Búsqueda y filtros funcionan
- [ ] Paginación correcta (si aplica)
- [ ] Exportación CSV funcional
- [ ] Descarga de PDFs funcional

### **Seguridad**
- [ ] JWT tokens válidos
- [ ] Refresh token automático
- [ ] Autorización por rol funcional
- [ ] Passwords encriptados
- [ ] Validación de entrada
- [ ] No hay XSS/SQL Injection
- [ ] Audit trail registrado

### **UX/UI**
- [ ] Responsive en mobile
- [ ] Responsive en tablet
- [ ] Responsive en desktop
- [ ] Toasts notificaciones visibles
- [ ] Modales funcionan
- [ ] Formularios validan
- [ ] Mensajes de error claros

### **Performance**
- [ ] Carga inicial < 3s
- [ ] APIs responden < 200ms
- [ ] No hay memory leaks
- [ ] Smooth scrolling
- [ ] Sin parpadeos (flicker)

### **Datos**
- [ ] Datos persisten correctamente
- [ ] Auditoría registra cambios
- [ ] Soft deletes funcionan
- [ ] Timestamps actualizados
- [ ] Relaciones intactas

### **Navegación**
- [ ] Menú accesible
- [ ] Rutas protegidas
- [ ] Breadcrumbs claros
- [ ] Links funcionales
- [ ] Botones intuitivos

---

## ?? RESULTADOS RESUMEN

| Área | Pasados | Fallidos | % Éxito |
|------|---------|----------|---------|
| Autenticación | / | / | %|
| Solicitudes | / | / | %|
| Aprobaciones | / | / | %|
| Colillas | / | / | %|
| Asistencia | / | / | %|
| Nómina | / | / | %|
| Aguinaldo | / | / | %|
| Liquidación | / | / | %|
| Mantenimientos | / | / | %|
| Reportes | / | / | %|
| Seguridad | / | / | %|
| Validaciones | / | / | %|
| **TOTAL** | **/** | **/** | **%**|

---

## ?? CONCLUSIÓN

Ejecutar todas las pruebas y documentar resultados. Una tasa de éxito **? 95%** se considera ACEPTABLE.

**Fecha de Testing:** _______________  
**Tester:** _______________  
**Firma:** _______________

---

*Documento de Testing - TFG Sistema de Nómina y Personal*
