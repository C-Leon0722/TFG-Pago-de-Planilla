# ?? GUÍA COPILOT - Implementación Paso a Paso del Sistema de Planilla

## ?? Cómo Usar Esta Guía

Esta guía está diseñada para que **Copilot haga el 90% del trabajo**. 

### Metodología:
1. ? **Tú haces**: Setup inicial y configuración (Fase 0)
2. ?? **Copilot hace**: Todo el código (Fases 1-12)
3. ? **Tú verificas**: Que funcione según el checklist

### Estrategia:
- **Primero VISUAL** ? Pantallas con datos MOCK (hardcodeados)
- **Luego REAL** ? Conectar con backend y funcionalidad real

### Por cada fase encontrarás:
- ?? **Archivos de contexto**: Qué archivos abrir antes de pedir ayuda
- ?? **Prompt para Copilot**: Exactamente qué decirle
- ? **Resultado esperado**: Qué debe crear
- ?? **Checklist de verificación**: Cómo saber que funcionó

---

## ?? FASE 0: Setup Inicial (MANUAL - 1-2 horas)

### Paso 0.1: Crear Proyecto y Estructura

```bash
# Crear proyecto
dotnet new blazorwasm -n FrontendTFG -f net10.0
cd FrontendTFG

# Instalar dependencias
dotnet add package Blazored.SessionStorage --version 2.4.0
dotnet add package Microsoft.AspNetCore.Components.Authorization --version 10.0.2
dotnet add package Microsoft.AspNetCore.SignalR.Client --version 10.0.2
dotnet add package Microsoft.AspNetCore.WebUtilities --version 10.0.2
```

### Paso 0.2: Crear Carpetas

```bash
mkdir Components
mkdir Components\CustomSelect
mkdir Components\Icon
mkdir Layout
mkdir Modals
mkdir Pages
mkdir Pages\Employee
mkdir Pages\Director
mkdir Pages\RRHH
mkdir Pages\Shared
mkdir Providers
mkdir Services
mkdir Utils
mkdir Validations
mkdir wwwroot\assets
```

### Paso 0.3: Copiar Archivos Críticos

**Desde FrontendIntacoTransportistas a FrontendTFG:**

Copiar estos archivos:
- `Services/ApiService.cs`
- `Services/AccessTokenService.cs`
- `Services/ToastService.cs`
- `Interface/IAccessTokenService.cs`
- `Providers/CustomAuthStateProvider.cs`
- `Providers/CookieDelegatingHandler.cs`
- `Components/DataTable.razor`
- `Components/Pagination.razor`
- `Components/ToastContainer.razor`
- `Components/CustomSelect/CustomSelect.razor`
- `Components/CustomSelect/CustomSelectModel.cs`
- `Components/Icon/Icon.razor`
- `Components/Icon/IconNames.cs`
- `Utils/ModalNavigation.cs`
- `wwwroot/css/app.css`

**IMPORTANTE**: Después de copiar, ejecutar buscar/reemplazar:
```
FrontendIntacoTransportistas ? FrontendTFG
```

### Paso 0.4: Crear `Utils/RoleConstants.cs`

```csharp
namespace FrontendTFG.Utils;

public static class RoleConstants
{
    public const string RRHH = "019b6cd2-d134-765f-be73-0102b05d4686";
    public const string Director = "019b6ccb-2ae4-79fe-afbf-7edd58a906cd";
    public const string Admin = "019b6ccb-71f7-7cd3-9ff7-8a77b68682e7";
    public const string Colaborador = "019b6cd4-8d9b-7909-8343-e435b624624c";
}
```

### Paso 0.5: Crear `Utils/RolesHelper.cs`

```csharp
namespace FrontendTFG.Utils;

public static class RolesHelper
{
    private static string? _currentUserRole;
    
    public static void Initialize(Guid roleUuid)
    {
        _currentUserRole = roleUuid.ToString().ToLowerInvariant();
    }

    public static void Clear()
    {
        _currentUserRole = null;
    }

    public static bool IsAdmin(Guid? value = null) =>
        (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.Admin.ToLowerInvariant();

    public static bool IsRRHH(Guid? value = null) =>
        (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.RRHH.ToLowerInvariant();

    public static bool IsDirector(Guid? value = null) =>
        (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.Director.ToLowerInvariant();

    public static bool IsColaborador(Guid? value = null) =>
        (value?.ToString().ToLowerInvariant() ?? _currentUserRole) == RoleConstants.Colaborador.ToLowerInvariant();
}
```

### Paso 0.6: Configurar `wwwroot/appsettings.json`

```json
{
  "ConnectionApi": "https://localhost:7000",
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

### Paso 0.7: Verificar que Compila

```bash
dotnet build
```

? **Debe compilar sin errores**. Si hay errores de namespace, corregir con buscar/reemplazar.

---

## ?? FASE 1: Login Visual (MOCK) - 30 minutos

**Objetivo**: Crear una página de login funcional con datos hardcodeados (sin backend).

### ?? Archivos de Contexto (Abrir antes de pedirle a Copilot)

1. `GUIA_MIGRACION_ARQUITECTURA_BLAZOR.md` (este documento)
2. `Utils/RoleConstants.cs`
3. `Providers/CustomAuthStateProvider.cs`
4. `Services/ToastService.cs`
5. `wwwroot/css/app.css`

### ?? Prompt para Copilot

```markdown
Necesito crear la página de LOGIN para el sistema de gestión de planilla (FrontendTFG).

**Contexto**:
- Blazor WebAssembly (.NET 10)
- Namespace: `FrontendTFG.*`
- UI en español, código en inglés
- Paleta corporativa: Primary #0C226F, Secondary #5D6B9F

**Requisitos**:

1. Crear `Pages/Login.razor`:
   - Ruta: `@page "/login"`
   - Layout mínimo (sin MainLayout)
   - Formulario centrado en pantalla:
     - Input Email (required, email validation)
     - Input Password (required, type password)
     - Checkbox "Recordarme"
     - Botón "Iniciar Sesión" (btn-primary, full width)
   - Usar Bootstrap 5
   - Estado de carga (spinner en botón al submit)

2. Por ahora usar datos MOCK (hardcodeados):
   - Si email = "admin@kai.com" y password = "123456" ? Login exitoso
   - Si email = "colaborador@kai.com" y password = "123456" ? Login exitoso
   - Cualquier otra combinación ? Error "Credenciales inválidas"

3. Al login exitoso:
   - Simular que guardamos usuario en SessionStorage
   - Mostrar toast success "Sesión iniciada correctamente"
   - Navegar a `/dashboard`

4. Crear `Pages/Dashboard.razor` básico:
   - Ruta: `@page "/dashboard"`
   - Solo un título h1 "Dashboard" y un mensaje "Bienvenido"

5. Crear `_Imports.razor` con imports necesarios:
   - Blazor basics
   - Authorization
   - FrontendTFG namespaces

6. Crear `Program.cs` básico:
   - Registrar servicios necesarios
   - SessionStorage
   - AuthenticationStateProvider (CustomAuthStateProvider)
   - ToastService
   - HttpClient básico

7. Crear `App.razor` con:
   - CascadingAuthenticationState
   - Router con NotFound
   - ToastContainer

**Estilos**:
- Usar variables CSS:
  ```css
  --primary-color: #0C226F;
  --secondary-color: #5D6B9F;
  ```
- Formulario con max-width 400px, centrado vertical y horizontal
- Card con shadow

**NO**:
- No conectar con backend aún
- No implementar refresh tokens aún
- No validaciones complejas

Por favor, crea todos estos archivos con código completo.
```

### ? Resultado Esperado

Copilot debe crear:
- ? `Pages/Login.razor` - Formulario completo con validaciones
- ? `Pages/Dashboard.razor` - Página básica
- ? `_Imports.razor` - Imports completos
- ? `Program.cs` - Configuración básica
- ? `App.razor` - Router con auth

### ?? Checklist de Verificación

```bash
dotnet run
```

- [ ] La app carga sin errores
- [ ] Navega automáticamente a `/login`
- [ ] El formulario se ve bien (centrado, con estilos)
- [ ] Login con "admin@kai.com" / "123456" ? Redirige a `/dashboard`
- [ ] Login con datos incorrectos ? Muestra toast error
- [ ] El toast aparece en la esquina inferior derecha

---

## ??? FASE 2: Layouts y Navegación (MOCK) - 45 minutos

**Objetivo**: Crear MainLayout con menú de navegación que cambia según el rol.

### ?? Archivos de Contexto

1. `Utils/RoleConstants.cs`
2. `Utils/RolesHelper.cs`
3. `Components/Icon/Icon.razor`
4. `Components/Icon/IconNames.cs`
5. `wwwroot/css/app.css`

### ?? Prompt para Copilot

```markdown
Necesito crear el Layout principal y el sistema de navegación por roles para FrontendTFG.

**Contexto**:
- Ya tengo Login funcional con datos MOCK
- Tengo 4 roles: Admin, RRHH, Director, Colaborador
- Namespace: `FrontendTFG.*`
- UI en español, código en inglés

**Requisitos**:

1. Crear `Layout/MainLayout.razor`:
   - Topbar horizontal (navbar) con fondo --primary-color (#0C226F):
     - Logo placeholder (texto "KAI CONSTRUCCIONES" por ahora)
     - Botón "Cerrar Sesión" a la derecha con icono
   - Sidebar vertical izquierdo con fondo --secondary-color (#5D6B9F):
     - Perfil de usuario arriba (icono + nombre + rol)
     - NavMenu debajo
   - Área de contenido principal a la derecha
   - Responsive (sidebar colapsable en mobile)

2. Crear `Layout/NavMenu.razor` con menú dinámico por rol:
   
   **Colaborador**:
   - ?? Inicio (href="dashboard")
   - ?? Mis Solicitudes (href="mis-solicitudes")
   - ?? Mis Colillas (href="mis-colillas")
   - ?? Asistencia (href="asistencia")
   - ?? Notificaciones (href="notificaciones")
   
   **Director**:
   - ?? Dashboard (href="dashboard")
   - ? Aprobaciones (href="aprobaciones")
   - ?? Notificaciones (href="notificaciones")
   
   **RRHH/Admin**:
   - ?? Dashboard (href="dashboard")
   - ?? Nómina (href="nomina")
   - ?? Aguinaldo (href="aguinaldo")
   - ?? Liquidación (href="liquidacion")
   - ?? Mantenimientos (href="mantenimientos")
   - ?? Reportes (href="reportes")
   - ?? Seguridad (href="seguridad")
   - ?? Notificaciones (href="notificaciones")

3. Para simular el rol actual:
   - Crear un servicio `Services/DemoAuthService.cs` que:
     - Guarde en localStorage el rol actual: "demoRole"
     - Métodos: `SetRole(string roleUuid)`, `GetCurrentRole()`, `GetCurrentUser()`
     - Por defecto: rol Colaborador

4. Actualizar `Pages/Login.razor`:
   - Según el email, asignar rol:
     - "admin@kai.com" ? Admin
     - "rrhh@kai.com" ? RRHH
     - "director@kai.com" ? Director
     - "colaborador@kai.com" ? Colaborador
   - Guardar rol en DemoAuthService

5. NavMenu debe mostrar solo las opciones del rol actual usando `<AuthorizeView>`

6. Crear páginas placeholder para todas las rutas:
   - `Pages/Employee/MisSolicitudes.razor`
   - `Pages/Employee/MisColillas.razor`
   - `Pages/Employee/Asistencia.razor`
   - `Pages/Director/Aprobaciones.razor`
   - `Pages/RRHH/Nomina.razor`
   - `Pages/RRHH/Aguinaldo.razor`
   - `Pages/RRHH/Liquidacion.razor`
   - `Pages/RRHH/Mantenimientos.razor`
   - `Pages/RRHH/Reportes.razor`
   - `Pages/RRHH/Seguridad.razor`
   - `Pages/Shared/Notificaciones.razor`
   
   Cada página solo con:
   ```razor
   @page "/ruta"
   <h1>Nombre de Página</h1>
   <p>Contenido pendiente...</p>
   ```

**Estilos**:
- Topbar: altura 60px, color blanco para texto
- Sidebar: ancho 250px, texto blanco, links con hover
- NavLink activo con fondo más claro

Por favor, crea todos estos archivos.
```

### ? Resultado Esperado

- ? `Layout/MainLayout.razor` - Layout completo funcional
- ? `Layout/NavMenu.razor` - Menú dinámico por rol
- ? `Services/DemoAuthService.cs` - Servicio de autenticación MOCK
- ? 11 páginas placeholder creadas
- ? Login actualizado para asignar roles

### ?? Checklist de Verificación

- [ ] Login con "colaborador@kai.com" ? Ver menú de Colaborador (5 items)
- [ ] Login con "director@kai.com" ? Ver menú de Director (3 items)
- [ ] Login con "rrhh@kai.com" ? Ver menú de RRHH (8 items)
- [ ] Click en cada link del menú ? Navega a página placeholder
- [ ] NavLink activo se resalta
- [ ] Botón "Cerrar Sesión" funciona ? Regresa a login

---

## ?? FASE 3: Página "Mis Solicitudes" con Datos MOCK - 1 hora

**Objetivo**: Crear la primera pantalla completa con tabla, filtros y botones (sin funcionalidad real).

### ?? Archivos de Contexto

1. `Components/DataTable.razor`
2. `Components/Pagination.razor`
3. `Components/Icon/Icon.razor`
4. `Components/CustomSelect/CustomSelect.razor`
5. `wwwroot/css/app.css`

### ?? Prompt para Copilot

```markdown
Necesito crear la página "Mis Solicitudes" completa con datos MOCK para el rol Colaborador.

**Contexto**:
- Blazor WASM, namespace FrontendTFG
- Ya tengo componentes: DataTable, Pagination, CustomSelect, Icon
- UI en español, código en inglés

**Requisitos**:

1. Actualizar `Pages/Employee/MisSolicitudes.razor`:

   **Layout de la página**:
   - Header con:
     - Título "Mis Solicitudes"
     - Botón "Nueva Solicitud" (btn-primary, con icono +)
   
   **Filtros (en cards o inline)**:
   - Filtro por Tipo (dropdown CustomSelect):
     - Todos
     - Vacaciones
     - Permisos
     - Incapacidades
     - Horas Extra
   
   - Filtro por Estado (dropdown CustomSelect):
     - Todos
     - Pendiente
     - Aprobada
     - Rechazada
   
   - Filtro por Rango de Fechas:
     - Fecha Inicio (input date)
     - Fecha Fin (input date)
   
   - Botón "Limpiar Filtros"
   
   **Tabla usando DataTable**:
   Columnas:
   - Tipo (badge con color según tipo)
   - Fecha Solicitud
   - Fecha Inicio
   - Fecha Fin
   - Estado (badge: Pendiente=warning, Aprobada=success, Rechazada=danger)
   - Días/Horas (según tipo)
   - Acciones (botones: Ver, Editar si pendiente, Eliminar si pendiente)

2. Crear modelo DTO:
   ```csharp
   // DTOs/RequestDTO.cs
   public class RequestDTO
   {
       public Guid Id { get; set; }
       public string Type { get; set; } // "Vacaciones", "Permisos", etc.
       public DateTime RequestDate { get; set; }
       public DateTime StartDate { get; set; }
       public DateTime EndDate { get; set; }
       public string Status { get; set; } // "Pendiente", "Aprobada", "Rechazada"
       public int DaysOrHours { get; set; }
       public string? Reason { get; set; }
       public string? ManagerComment { get; set; }
   }
   ```

3. Datos MOCK (en el código del componente):
   - Generar lista de 20 solicitudes ficticias
   - Mezclar tipos, estados y fechas
   - Usar Guid.NewGuid() para IDs

4. Lógica de filtros:
   - Filtrar la lista según los filtros activos
   - Pasar la lista filtrada a DataTable
   - DataTable maneja la paginación

5. Badges con colores:
   - Vacaciones: badge-info
   - Permisos: badge-primary
   - Incapacidades: badge-warning
   - Horas Extra: badge-secondary
   - Pendiente: badge-warning
   - Aprobada: badge-success
   - Rechazada: badge-danger

6. Botones de acción (por ahora solo muestran toast):
   - Ver ? Toast "Ver solicitud [ID]"
   - Editar ? Toast "Editar solicitud [ID]" (solo si Pendiente)
   - Eliminar ? Toast "Eliminar solicitud [ID]" (solo si Pendiente)

7. Botón "Nueva Solicitud":
   - Por ahora: Toast "Funcionalidad en desarrollo"

**Estilos**:
- Usar componente DataTable existente
- Filtros en una row con gap
- Badges bootstrap
- Botones de acción pequeños (btn-sm) con iconos

Por favor, crea/actualiza todos los archivos necesarios.
```

### ? Resultado Esperado

- ? `Pages/Employee/MisSolicitudes.razor` - Página completa funcional
- ? `DTOs/RequestDTO.cs` - Modelo de datos
- ? Tabla con 20 registros MOCK
- ? Filtros funcionando
- ? Paginación funcionando
- ? Badges con colores correctos

### ?? Checklist de Verificación

- [ ] Página carga con 20 solicitudes
- [ ] Filtro por tipo funciona
- [ ] Filtro por estado funciona
- [ ] Filtro por fechas funciona
- [ ] Botón "Limpiar Filtros" resetea todo
- [ ] Tabla pagina correctamente (10 items por página)
- [ ] Badges se ven con colores correctos
- [ ] Botones Ver/Editar/Eliminar muestran toasts
- [ ] Solo solicitudes "Pendiente" muestran Editar/Eliminar

---

## ?? FASE 4: Página "Aprobaciones" (Director) con MOCK - 1 hora

### ?? Archivos de Contexto

1. `Components/DataTable.razor`
2. `Pages/Employee/MisSolicitudes.razor` (como referencia)
3. `Utils/RoleConstants.cs`

### ?? Prompt para Copilot

```markdown
Necesito crear la página "Aprobaciones" para el rol Director con datos MOCK.

**Contexto**:
- Similar a "Mis Solicitudes" pero desde perspectiva del Director
- Director ve solicitudes de su equipo pendientes de aprobación
- Ya tengo DataTable y otros componentes

**Requisitos**:

1. Crear `Pages/Director/Aprobaciones.razor`:

   **Layout**:
   - Título "Aprobaciones de Solicitudes"
   - Tabs:
     - "Pendientes" (activo por defecto)
     - "Historial" (todas las que ya fueron aprobadas/rechazadas)
   
   **Filtros (tab Pendientes)**:
   - Por Colaborador (CustomSelect dropdown con nombres)
   - Por Tipo de Solicitud
   - Por Rango de Fechas
   - Botón "Limpiar Filtros"
   
   **Tabla en tab Pendientes**:
   Columnas:
   - Colaborador (nombre + avatar o iniciales)
   - Departamento
   - Tipo Solicitud (badge)
   - Fecha Solicitud
   - Período (fecha inicio - fecha fin)
   - Días/Horas
   - Motivo (tooltip o texto corto)
   - Acciones:
     - Botón "Aprobar" (btn-success, icono check)
     - Botón "Rechazar" (btn-danger, icono x)
     - Botón "Ver Detalles" (btn-info, icono eye)
   
   **Tabla en tab Historial**:
   - Igual pero con columna "Decisión" (badge Aprobada/Rechazada)
   - Columna "Fecha Decisión"
   - No tiene botones de acción

2. Crear modelo DTO:
   ```csharp
   // DTOs/ApprovalRequestDTO.cs
   public class ApprovalRequestDTO
   {
       public Guid Id { get; set; }
       public string EmployeeName { get; set; }
       public string Department { get; set; }
       public string Type { get; set; }
       public DateTime RequestDate { get; set; }
       public DateTime StartDate { get; set; }
       public DateTime EndDate { get; set; }
       public string Status { get; set; }
       public int DaysOrHours { get; set; }
       public string Reason { get; set; }
       public DateTime? DecisionDate { get; set; }
       public string? ManagerComment { get; set; }
   }
   ```

3. Datos MOCK:
   - Tab Pendientes: 15 solicitudes con Status = "Pendiente"
   - Tab Historial: 30 solicitudes con Status = "Aprobada" o "Rechazada"
   - Departamentos: "Ingeniería", "Contabilidad", "Operaciones", "Ventas"
   - Nombres ficticios de colaboradores

4. Lógica de botones (MOCK):
   - Aprobar ? Toast "Solicitud aprobada correctamente" + mover a Historial
   - Rechazar ? Modal para pedir comentario ? Toast "Solicitud rechazada" + mover a Historial
   - Ver Detalles ? Modal con todos los datos de la solicitud

5. Crear `Modals/ApprovalDetailModal.razor`:
   - Modal que muestra toda la info de la solicitud
   - Botones: Cerrar, Aprobar, Rechazar

6. Crear `Modals/RejectReasonModal.razor`:
   - Modal con textarea para comentario
   - Botones: Cancelar, Confirmar Rechazo

**Estilos**:
- Tabs bootstrap
- Tabla usando DataTable
- Botones de acción pequeños con iconos
- Modales centrados

Por favor, crea todos los archivos.
```

### ? Resultado Esperado

- ? `Pages/Director/Aprobaciones.razor` - Página con tabs
- ? `DTOs/ApprovalRequestDTO.cs`
- ? `Modals/ApprovalDetailModal.razor`
- ? `Modals/RejectReasonModal.razor`
- ? Tabs funcionando con datos MOCK

### ?? Checklist de Verificación

- [ ] Login como director ? Ver página Aprobaciones
- [ ] Tab Pendientes muestra 15 solicitudes
- [ ] Tab Historial muestra 30 solicitudes
- [ ] Filtros funcionan en ambos tabs
- [ ] Botón "Aprobar" mueve solicitud a Historial
- [ ] Botón "Rechazar" abre modal ? solicitud se mueve a Historial
- [ ] Botón "Ver Detalles" abre modal con info completa

---

## ?? FASE 5: Página "Mis Colillas" (Colaborador) con MOCK - 45 minutos

### ?? Archivos de Contexto

1. `Components/DataTable.razor`
2. `Components/Icon/Icon.razor`

### ?? Prompt para Copilot

```markdown
Necesito crear la página "Mis Colillas" para que el Colaborador vea y descargue sus recibos de pago.

**Contexto**:
- Sistema de planilla quincenal (dos períodos por mes)
- Por ahora solo MOCK, sin generar PDF real

**Requisitos**:

1. Crear `Pages/Employee/MisColillas.razor`:

   **Layout**:
   - Título "Mis Colillas de Pago"
   - Filtros:
     - Año (CustomSelect: 2023, 2024, 2025)
     - Mes (CustomSelect: Enero-Diciembre)
     - Período (CustomSelect: Todos, Primera Quincena, Segunda Quincena)
   
   **Tabla con DataTable**:
   Columnas:
   - Período (ej: "Enero 2024 - Primera Quincena")
   - Fecha Emisión
   - Salario Bruto
   - Deducciones
   - Salario Neto
   - Estado (badge: Disponible=success, Procesando=warning)
   - Acciones:
     - Botón "Descargar PDF" (btn-primary, icono download)
     - Botón "Ver Desglose" (btn-info, icono eye)

2. Crear modelo DTO:
   ```csharp
   // DTOs/PayslipDTO.cs
   public class PayslipDTO
   {
       public Guid Id { get; set; }
       public int Year { get; set; }
       public int Month { get; set; }
       public int Period { get; set; } // 1 o 2
       public DateTime IssueDate { get; set; }
       public decimal BaseSalary { get; set; }
       public decimal Overtime { get; set; }
       public decimal Bonuses { get; set; }
       public decimal GrossSalary { get; set; }
       public decimal SocialSecurity { get; set; }
       public decimal IncomeTax { get; set; }
       public decimal OtherDeductions { get; set; }
       public decimal TotalDeductions { get; set; }
       public decimal NetSalary { get; set; }
       public string Status { get; set; } // "Disponible", "Procesando"
   }
   ```

3. Datos MOCK:
   - Generar colillas de los últimos 12 meses (24 colillas en total)
   - Salarios aleatorios entre ?500,000 y ?1,200,000
   - Deducciones ~20-25% del bruto
   - Todas con Status = "Disponible"

4. Crear `Modals/PayslipDetailModal.razor`:
   - Modal que muestra desglose completo:
     - **Ingresos**:
       - Salario Base
       - Horas Extra
       - Bonificaciones
       - **Total Bruto**
     - **Deducciones**:
       - Seguro Social (CCSS)
       - Impuesto sobre la Renta
       - Otras Deducciones
       - **Total Deducciones**
     - **Neto a Pagar** (grande, destacado)
   - Botón "Descargar PDF"
   - Botón "Cerrar"

5. Lógica de botones (MOCK):
   - "Descargar PDF" ? Toast "Generando PDF..." (esperar 1 seg) ? Toast "PDF descargado"
   - "Ver Desglose" ? Abrir modal con el desglose

**Estilos**:
- Tabla con colores alternados
- Salario Neto en negrita
- Modal de desglose con secciones bien separadas
- Totales destacados

Por favor, crea todos los archivos.
```

### ? Resultado Esperado

- ? `Pages/Employee/MisColillas.razor`
- ? `DTOs/PayslipDTO.cs`
- ? `Modals/PayslipDetailModal.razor`
- ? Tabla con 24 colillas MOCK

### ?? Checklist de Verificación

- [ ] Página muestra 24 colillas (12 meses x 2 quincenas)
- [ ] Filtro por año funciona
- [ ] Filtro por mes funciona
- [ ] Filtro por período funciona
- [ ] Botón "Ver Desglose" abre modal con datos correctos
- [ ] Botón "Descargar PDF" muestra toast
- [ ] Desglose suma correctamente (Bruto - Deducciones = Neto)

---

## ?? FASE 6: Página "Asistencia" (Colaborador) con MOCK - 30 minutos

### ?? Prompt para Copilot

```markdown
Necesito crear la página "Asistencia" donde el Colaborador marca entrada/salida.

**Contexto**:
- Por ahora solo visual con MOCK
- El colaborador puede marcar entrada y salida cada día

**Requisitos**:

1. Crear `Pages/Employee/Asistencia.razor`:

   **Layout**:
   - Título "Control de Asistencia"
   
   **Sección Superior (Card grande)**:
   - Fecha y hora actual (actualizada cada segundo)
   - Estado actual: "No has marcado entrada hoy" o "Entrada: 08:00 AM"
   - Dos botones grandes:
     - "Marcar Entrada" (btn-success, icono login, solo si no ha marcado)
     - "Marcar Salida" (btn-danger, icono logout, solo si ya marcó entrada)
   
   **Historial (Tabla con DataTable)**:
   - Últimos 30 días
   - Columnas:
     - Fecha
     - Entrada (hora)
     - Salida (hora)
     - Horas Trabajadas
     - Estado (badge: Completo=success, Incompleto=warning, Ausente=danger)
   
2. Crear modelo DTO:
   ```csharp
   // DTOs/AttendanceDTO.cs
   public class AttendanceDTO
   {
       public Guid Id { get; set; }
       public DateTime Date { get; set; }
       public DateTime? CheckIn { get; set; }
       public DateTime? CheckOut { get; set; }
       public TimeSpan? HoursWorked { get; set; }
       public string Status { get; set; } // "Completo", "Incompleto", "Ausente"
   }
   ```

3. Datos MOCK:
   - Generar historial de últimos 30 días
   - Mezclar: días completos, días solo con entrada, días ausentes
   - Horas trabajadas entre 7-9 horas para días completos
   - Día actual sin marcar

4. Lógica de marcado (MOCK):
   - Al hacer click en "Marcar Entrada":
     - Guardar hora actual
     - Actualizar estado
     - Toast "Entrada marcada correctamente"
   - Al hacer click en "Marcar Salida":
     - Guardar hora actual
     - Calcular horas trabajadas
     - Toast "Salida marcada correctamente"
   - Guardar en localStorage para simular persistencia

**Estilos**:
- Card superior grande y destacado
- Botones grandes con iconos
- Reloj digital grande
- Tabla con estados coloreados

Por favor, crea los archivos necesarios.
```

### ? Resultado Esperado

- ? `Pages/Employee/Asistencia.razor`
- ? `DTOs/AttendanceDTO.cs`
- ? Reloj funcionando
- ? Botones de marcar funcionando

### ?? Checklist de Verificación

- [ ] Reloj se actualiza cada segundo
- [ ] Botón "Marcar Entrada" aparece solo si no ha marcado
- [ ] Al marcar entrada ? botón cambia a "Marcar Salida"
- [ ] Al marcar salida ? calcula horas trabajadas
- [ ] Historial muestra últimos 30 días con estados
- [ ] Los marcados se guardan en localStorage (persisten al recargar)

---

## ?? FASE 7: Página "Notificaciones" con MOCK - 30 minutos

### ?? Prompt para Copilot

```markdown
Necesito crear la página "Notificaciones" que será compartida por todos los roles.

**Contexto**:
- Cada rol ve notificaciones relevantes a su función
- Por ahora MOCK, sin backend

**Requisitos**:

1. Crear `Pages/Shared/Notificaciones.razor`:

   **Layout**:
   - Título "Notificaciones"
   - Filtros:
     - Por Tipo (Todos, Solicitudes, Colillas, Aprobaciones, Sistema)
     - Por Estado (Todas, No Leídas, Leídas)
   - Botón "Marcar todas como leídas"
   
   **Lista de notificaciones** (no usar DataTable, usar cards):
   - Card por cada notificación:
     - Icono según tipo (campana, check, alerta, info)
     - Título
     - Mensaje
     - Fecha/Hora
     - Badge "Nueva" si no leída
     - Click en card ? marcar como leída + navegar a destino

2. Crear modelo DTO:
   ```csharp
   // DTOs/NotificationDTO.cs
   public class NotificationDTO
   {
       public Guid Id { get; set; }
       public string Type { get; set; } // "Solicitud", "Colilla", "Aprobacion", "Sistema"
       public string Title { get; set; }
       public string Message { get; set; }
       public DateTime CreatedAt { get; set; }
       public bool IsRead { get; set; }
       public string? Link { get; set; } // Ruta a donde navegar
   }
   ```

3. Datos MOCK según rol:
   
   **Colaborador**:
   - "Tu solicitud de vacaciones fue aprobada" ? Link: /mis-solicitudes
   - "Colilla disponible: Enero 2024 - Primera Quincena" ? Link: /mis-colillas
   - "Tienes 3 días de vacaciones pendientes"
   
   **Director**:
   - "Nueva solicitud de Juan Pérez - Vacaciones" ? Link: /aprobaciones
   - "Solicitud de María López fue aprobada por ti"
   
   **RRHH**:
   - "Planilla de Enero 2024 cerrada"
   - "Aguinaldo calculado para 45 colaboradores"
   - "Nueva solicitud de incapacidad pendiente de revisión"

4. Lógica:
   - Click en notificación ? marcar como leída + navegar
   - Botón "Marcar todas como leídas" ? todas pasan a leídas
   - Guardar estado en localStorage
   - Contador de no leídas en badge

**Estilos**:
- Cards con borde si no leída
- Iconos de colores según tipo
- Fecha en formato relativo ("Hace 5 minutos", "Hace 2 horas")

Por favor, crea los archivos necesarios.
```

### ? Resultado Esperado

- ? `Pages/Shared/Notificaciones.razor`
- ? `DTOs/NotificationDTO.cs`
- ? Notificaciones diferentes por rol

### ?? Checklist de Verificación

- [ ] Login como colaborador ? Ver notificaciones de colaborador
- [ ] Login como director ? Ver notificaciones de director
- [ ] Filtros funcionan
- [ ] Click en notificación ? navega a la página correcta
- [ ] Notificaciones no leídas tienen badge "Nueva"
- [ ] Botón "Marcar todas como leídas" funciona
- [ ] Estado persiste en localStorage

---

## ?? FASE 8: Agregar Campana de Notificaciones en Topbar - 30 minutos

### ?? Prompt para Copilot

```markdown
Necesito agregar un ícono de campana con badge en el topbar para acceso rápido a notificaciones.

**Contexto**:
- Ya tengo página de Notificaciones funcionando
- Quiero campana en MainLayout que muestre:
  - Badge con número de no leídas
  - Dropdown con top 5 notificaciones
  - Link "Ver todas"

**Requisitos**:

1. Actualizar `Layout/MainLayout.razor`:
   - Agregar entre logo y botón cerrar sesión:
     - Ícono campana (Icon component)
     - Badge posicionado arriba a la derecha con count
     - Click ? toggle dropdown

2. Dropdown de notificaciones:
   - Muestra las 5 notificaciones más recientes
   - Cada item:
     - Título en negrita
     - Mensaje corto (max 60 caracteres)
     - Tiempo relativo ("Hace 5 min")
     - Fondo gris si no leída
   - Footer del dropdown:
     - Link "Ver todas las notificaciones" ? navega a /notificaciones
     - Link "Marcar todas como leídas"
   
3. Crear servicio `Services/NotificationService.cs`:
   - Obtener notificaciones desde localStorage
   - Método `GetUnreadCount()`
   - Método `GetRecent(int count)`
   - Método `MarkAsRead(Guid id)`
   - Método `MarkAllAsRead()`
   - Evento `OnNotificationChanged` para actualizar UI

4. Inyectar NotificationService en:
   - MainLayout (para campana)
   - Pages/Shared/Notificaciones.razor (para lista completa)

**Estilos**:
- Badge rojo circular pequeño
- Dropdown con max-height 400px, scroll si es necesario
- Items con separador entre ellos
- Hover en items

Por favor, actualiza/crea los archivos necesarios.
```

### ? Resultado Esperado

- ? `Layout/MainLayout.razor` actualizado con campana
- ? `Services/NotificationService.cs` creado
- ? Dropdown funcionando

### ?? Checklist de Verificación

- [ ] Campana aparece en topbar
- [ ] Badge muestra número correcto de no leídas
- [ ] Click en campana ? toggle dropdown
- [ ] Dropdown muestra top 5 notificaciones
- [ ] Click en notificación del dropdown ? navega y marca como leída
- [ ] Link "Ver todas" ? navega a /notificaciones
- [ ] Badge se actualiza al marcar como leídas

---

## ??? FASE 9: Páginas de RRHH (Placeholders) - 30 minutos

### ?? Prompt para Copilot

```markdown
Necesito crear las páginas básicas para el rol RRHH con estructura visual pero sin funcionalidad.

**Contexto**:
- RRHH tiene 6 páginas principales de gestión
- Por ahora solo estructura y layout, sin datos ni funcionalidad

**Requisitos**:

Crear estas páginas con estructura básica:

1. `Pages/RRHH/Nomina.razor`:
   - Título "Gestión de Nómina"
   - Descripción: "Cálculo y procesamiento de planilla quincenal"
   - Tabs:
     - "Período Actual" (card con info: período, estado, total colaboradores)
     - "Historial" (tabla placeholder)
   - Botones: "Procesar Planilla", "Generar Reportes"

2. `Pages/RRHH/Aguinaldo.razor`:
   - Título "Cálculo de Aguinaldo"
   - Card con info del año actual
   - Tabla placeholder de colaboradores
   - Botón "Calcular Aguinaldo"

3. `Pages/RRHH/Liquidacion.razor`:
   - Título "Liquidaciones"
   - Formulario para buscar colaborador
   - Tabla de liquidaciones pendientes
   - Botón "Nueva Liquidación"

4. `Pages/RRHH/Mantenimientos.razor`:
   - Título "Mantenimientos"
   - Grid de cards con enlaces:
     - Departamentos
     - Puestos
     - Tipos de Deducción
     - Tipos de Bonificación
     - Configuración General

5. `Pages/RRHH/Reportes.razor`:
   - Título "Reportes y Estadísticas"
   - Grid de cards con reportes disponibles:
     - Reporte de Planilla Mensual
     - Reporte de Vacaciones
     - Reporte de Incapacidades
     - Reporte de Horas Extra
     - Dashboard Analítico
   - Cada card con icono y descripción

6. `Pages/RRHH/Seguridad.razor`:
   - Título "Gestión de Usuarios y Seguridad"
   - Tabs:
     - "Usuarios" (tabla placeholder)
     - "Roles" (tabla placeholder)
     - "Auditoría" (tabla placeholder)
   - Botones: "Nuevo Usuario", "Configurar Roles"

**Estilos**:
- Usar Bootstrap cards
- Tabs donde sea necesario
- Botones con iconos
- Tablas placeholder con mensaje "Funcionalidad en desarrollo"

Por favor, crea todas estas páginas.
```

### ? Resultado Esperado

- ? 6 páginas de RRHH creadas con estructura básica

### ?? Checklist de Verificación

- [ ] Login como RRHH ? Todas las páginas cargan sin error
- [ ] Cada página tiene título y estructura básica
- [ ] Navegación entre páginas funciona
- [ ] Se ve profesional aunque no tenga funcionalidad

---

## ?? FASE 10: Modo Demo en Topbar - 45 minutos

**Objetivo**: Permitir cambiar de rol sin hacer logout, para probar la UI.

### ?? Prompt para Copilot

```markdown
Necesito implementar un "Modo Demo" en el topbar que permita cambiar de rol sin logout.

**Contexto**:
- Útil para probar diferentes vistas sin hacer login cada vez
- Solo para desarrollo/demo, no para producción

**Requisitos**:

1. Agregar en `Layout/MainLayout.razor`, en el topbar:
   - Switch/Toggle "Modo Demo" (OFF por defecto)
   - Cuando está ON:
     - Dropdown "Cambiar Rol" con opciones:
       - ?? Colaborador
       - ?? Director
       - ?? RRHH
       - ?? Admin
   - Cuando cambia rol ? refrescar vista automáticamente

2. Crear `Services/DemoModeService.cs`:
   - Guardar en localStorage:
     - `demo.enabled` (bool)
     - `demo.roleUuid` (string)
     - `demo.accountUuid` (Guid)
     - `demo.userName` (string)
   - Métodos:
     - `EnableDemo()`
     - `DisableDemo()`
     - `IsEnabled()` ? bool
     - `SetRole(roleUuid, userName)`
     - `GetCurrentRole()` ? roleUuid

3. Modificar `Providers/CustomAuthStateProvider.cs`:
   - Al obtener `GetAuthenticationStateAsync()`:
     - Si `DemoModeService.IsEnabled()`:
       - Crear claims fake con rol de demo
     - Si no:
       - Usar JWT real (comportamiento actual)

4. Modificar `Layout/NavMenu.razor`:
   - El menú debe reaccionar al cambio de rol en demo mode
   - Usar `AuthorizeView` que escuche los cambios de claims

5. UI del Modo Demo:
   - Switch con label "Modo Demo"
   - Dropdown solo visible si switch está ON
   - Indicador visual que estás en modo demo (badge pequeño "DEMO" en el perfil)

**Estilos**:
- Switch toggle estilo moderno
- Dropdown compacto
- Badge "DEMO" en color naranja

Por favor, crea/actualiza los archivos necesarios.
```

### ? Resultado Esperado

- ? `Services/DemoModeService.cs` creado
- ? `Providers/CustomAuthStateProvider.cs` actualizado
- ? `Layout/MainLayout.razor` con switch y dropdown
- ? `Layout/NavMenu.razor` reacciona a cambios

### ?? Checklist de Verificación

- [ ] Switch "Modo Demo" aparece en topbar
- [ ] Al activarlo ? aparece dropdown de roles
- [ ] Cambiar a "Colaborador" ? menú muestra 5 items
- [ ] Cambiar a "Director" ? menú muestra 3 items
- [ ] Cambiar a "RRHH" ? menú muestra 8 items
- [ ] Badge "DEMO" aparece en el perfil cuando está activo
- [ ] Desactivar modo demo ? vuelve a requerir login real

---

## ?? FASE 11: Conectar con Backend Real - Login - 1 hora

**Objetivo**: Reemplazar login MOCK con autenticación real contra el backend.

### ?? Archivos de Contexto (Backend)

1. Abrir en backend: `TrasportistAPI/Endpoints/Security/AuthEndpoints.cs`
2. Ver estructura de `LoginDTO` y `LoginResponse`
3. Verificar endpoint: `POST /api/auth/login`

### ?? Prompt para Copilot

```markdown
Necesito conectar el login con el backend real.

**Contexto Backend**:
- Endpoint: `POST /api/auth/login`
- Request: `{ "email": "string", "password": "string" }`
- Response: `LoginResponse` con:
  - `UserUuid`
  - `UserName`
  - `UserEmail`
  - `RoleName`
  - `RoleUuid`
  - `AccessToken`
  - `AccessTokenExpiration`
  - `IsTemporaryPassword`

**Archivos de contexto**:
```
{Copiar aquí el código de AuthEndpoints.cs del backend}
```

**Requisitos**:

1. Actualizar `Pages/Login.razor`:
   - Eliminar lógica MOCK
   - Llamar a `ApiService.PostApiDataAsync<LoginResponse>("api/auth/login", loginDto)`
   - Manejar respuesta:
     - Si exitoso:
       - Guardar en SessionStorage vía `CustomAuthStateProvider.SetCurrentUser(...)`
       - Inicializar `RolesHelper.Initialize(response.RoleUuid)`
       - Mostrar toast success
       - Si `IsTemporaryPassword == true`:
         - Mostrar modal para cambiar contraseña
       - Si no:
         - Navegar a `/dashboard`
     - Si falla:
       - Mostrar toast error con mensaje del backend

2. Actualizar `Services/ApiService.cs`:
   - Verificar que el método `PostApiDataAsync` existe
   - Asegurar que maneja errores HTTP correctamente

3. Actualizar `Providers/CustomAuthStateProvider.cs`:
   - Método `SetCurrentUser` debe recibir todos los datos del LoginResponse
   - Guardar en SessionStorage con key "UserInfo"
   - Notificar cambio de autenticación

4. Crear `Modals/ChangeTemporaryPasswordModal.razor` (si no existe):
   - Modal que se abre si `IsTemporaryPassword == true`
   - Campos:
     - Contraseña actual (readonly, ya la conocemos)
     - Nueva contraseña (input password, validación de complejidad)
     - Confirmar nueva contraseña
   - Botón "Cambiar Contraseña"
   - Llamar a endpoint `POST /api/auth/change-temporary-password`

5. Configurar `wwwroot/appsettings.json`:
   - `ConnectionApi`: URL real del backend (ej: `https://localhost:7000`)

6. Verificar `Program.cs`:
   - HttpClient configurado con BaseAddress desde appsettings
   - CookieDelegatingHandler registrado para enviar cookies

**Manejo de errores**:
- 401: "Credenciales inválidas"
- 500: "Error del servidor, intenta más tarde"
- Network error: "No se pudo conectar con el servidor"

Por favor, actualiza los archivos necesarios.
```

### ? Resultado Esperado

- ? Login real funcionando
- ? Token guardado en SessionStorage
- ? Navegación correcta según rol del backend
- ? Modal de cambio de contraseña si aplica

### ?? Checklist de Verificación

- [ ] Login con credenciales reales del backend ? redirige a dashboard
- [ ] Login con credenciales incorrectas ? muestra error
- [ ] Token se guarda en SessionStorage
- [ ] Claims se crean correctamente con datos del backend
- [ ] Menú muestra opciones según rol real del backend
- [ ] Si backend está apagado ? mensaje de error claro

---

## ?? FASE 12: Conectar "Mis Solicitudes" con Backend Real - 1.5 horas

### ?? Archivos de Contexto (Backend)

Abrir y analizar:
1. Endpoint que devuelve solicitudes del colaborador
2. DTOs de Request
3. Endpoint para crear solicitud

### ?? Prompt para Copilot

```markdown
Necesito conectar la página "Mis Solicitudes" con el backend real.

**Contexto Backend**:
- Endpoint: `GET /api/requests/my` ? lista de solicitudes del usuario autenticado
- Endpoint: `POST /api/requests/vacation` ? crear solicitud de vacaciones
- Endpoint: `POST /api/requests/permission` ? crear solicitud de permiso
- Endpoint: `DELETE /api/requests/{uuid}` ? eliminar solicitud (solo si está pendiente)

**Archivos de contexto**:
```
{Si el backend tiene los endpoints, pégalos aquí. Si no, usa estos mock:}

GET /api/requests/my
Response: RequestDTO[]

POST /api/requests/vacation
Request: { startDate, endDate, reason }
Response: RequestDTO

DELETE /api/requests/{uuid}
Response: { success: bool, message: string }
```

**Requisitos**:

1. Actualizar `Pages/Employee/MisSolicitudes.razor`:
   - En `OnInitializedAsync()`:
     - Llamar a `ApiService.GetApiDataAsync<List<RequestDTO>>("api/requests/my")`
     - Mostrar spinner mientras carga
     - Si hay error, mostrar mensaje
   - Eliminar datos MOCK
   - Usar datos reales del backend
   
2. Implementar funcionalidad de botones:
   - **Eliminar**:
     - Modal de confirmación "¿Eliminar solicitud?"
     - Llamar a `ApiService.DeleteApiDataAsync($"api/requests/{id}")`
     - Si exitoso: remover de lista + toast success
     - Si error: toast error
   
3. Crear modal `Modals/CreateRequestModal.razor`:
   - Tipo de solicitud (dropdown: Vacaciones, Permisos, Incapacidad, Horas Extra)
   - Según el tipo, campos diferentes:
     - **Vacaciones/Permisos**:
       - Fecha Inicio (date)
       - Fecha Fin (date)
       - Motivo (textarea)
     - **Horas Extra**:
       - Fecha (date)
       - Horas (number)
       - Justificación (textarea)
     - **Incapacidad**:
       - Fecha Inicio
       - Fecha Fin
       - Archivo adjunto (file upload)
       - Motivo
   - Botón "Crear Solicitud"
   - Validaciones:
     - Fechas requeridas
     - Fecha fin >= fecha inicio
     - Motivo requerido (min 10 caracteres)
   
4. Conectar botón "Nueva Solicitud":
   - Abrir modal CreateRequestModal
   - Al enviar formulario:
     - Llamar al endpoint correspondiente según tipo
     - Si exitoso: cerrar modal + toast success + recargar lista
     - Si error: mostrar error en modal

5. Implementar validación de cutoff 24h:
   - Crear `Utils/PayrollPeriodHelper.cs`:
     ```csharp
     public static class PayrollPeriodHelper
     {
         public static (bool isValid, string errorMessage) ValidateCutoff()
         {
             var now = DateTime.UtcNow;
             var periodEnd = GetCurrentPeriodEnd();
             var cutoff = periodEnd.AddHours(-24);
             
             if (now > cutoff)
             {
                 return (false, "No se pueden crear solicitudes 24 horas antes del cierre del período");
             }
             return (true, "");
         }
         
         public static DateTime GetCurrentPeriodEnd()
         {
             var now = DateTime.Now;
             if (now.Day <= 15)
                 return new DateTime(now.Year, now.Month, 15, 23, 59, 59);
             else
                 return new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month), 23, 59, 59);
         }
     }
     ```
   - Usar esta validación antes de permitir crear/editar solicitudes
   - Mostrar mensaje de error si está fuera de cutoff

**Estilos y UX**:
- Spinner durante carga
- Mensaje si no hay solicitudes: "No tienes solicitudes aún. ¡Crea tu primera solicitud!"
- Modal responsive
- Validaciones inline con mensajes en español

Por favor, actualiza/crea los archivos necesarios.
```

### ? Resultado Esperado

- ? Tabla muestra solicitudes reales del backend
- ? Botón "Nueva Solicitud" funciona
- ? Modal de crear solicitud funciona
- ? Validación de cutoff funciona
- ? Eliminar solicitud funciona

### ?? Checklist de Verificación

- [ ] Página carga solicitudes reales del backend
- [ ] Si backend devuelve error ? muestra mensaje
- [ ] Botón "Nueva Solicitud" abre modal
- [ ] Formulario valida campos requeridos
- [ ] Crear solicitud ? se guarda en backend y aparece en tabla
- [ ] Eliminar solicitud pendiente ? se elimina del backend
- [ ] Validación de cutoff 24h funciona (mostrar error si aplica)

---

## ?? FASE 13: Conectar "Aprobaciones" con Backend Real - 1.5 horas

### ?? Prompt para Copilot

```markdown
Necesito conectar la página "Aprobaciones" del Director con el backend real.

**Contexto Backend**:
- Endpoint: `GET /api/approvals/pending` ? solicitudes pendientes del departamento del director
- Endpoint: `POST /api/approvals/{uuid}/approve` ? aprobar solicitud
- Endpoint: `POST /api/approvals/{uuid}/reject` ? rechazar solicitud (con comentario)
  Request: `{ comment: string }`

**Requisitos**:

1. Actualizar `Pages/Director/Aprobaciones.razor`:
   - En `OnInitializedAsync()`:
     - Tab Pendientes: `GET /api/approvals/pending`
     - Tab Historial: `GET /api/approvals/history`
   - Eliminar datos MOCK
   - Usar datos reales
   
2. Implementar funcionalidad de botones:
   
   **Aprobar**:
   - Modal de confirmación:
     - "¿Aprobar solicitud de [Nombre]?"
     - Mostrar resumen: tipo, período, días/horas
     - Botones: "Cancelar", "Aprobar"
   - Al confirmar:
     - `POST /api/approvals/{uuid}/approve`
     - Si exitoso: mover a historial + toast success
     - Si error: toast error
   
   **Rechazar**:
   - Modal con textarea:
     - "Motivo del rechazo" (requerido, min 20 caracteres)
     - Botones: "Cancelar", "Rechazar"
   - Al confirmar:
     - `POST /api/approvals/{uuid}/reject` con `{ comment }`
     - Si exitoso: mover a historial + toast success
     - Si error: toast error

3. Actualizar `Modals/ApprovalDetailModal.razor`:
   - Mostrar todos los datos de la solicitud
   - Si hay archivo adjunto (incapacidad), botón para descargar
   - Botones: "Aprobar", "Rechazar", "Cerrar"

4. Implementar validación:
   - Director solo puede ver solicitudes de su departamento (backend debe filtrar)
   - Si intenta aprobar solicitud de otro depto ? error del backend

5. Estados en tiempo real (opcional, si usas SignalR):
   - Si otro director aprueba una solicitud ? actualizar tabla automáticamente

**Manejo de errores**:
- 403: "No tienes permiso para aprobar esta solicitud"
- 404: "Solicitud no encontrada"
- 409: "Esta solicitud ya fue procesada"

Por favor, actualiza los archivos necesarios.
```

### ? Resultado Esperado

- ? Aprobaciones funcionan con backend real
- ? Filtro por departamento funciona
- ? Aprobar/Rechazar actualiza en backend

### ?? Checklist de Verificación

- [ ] Login como director ? ver solicitudes pendientes reales
- [ ] Solo ve solicitudes de su departamento
- [ ] Aprobar solicitud ? se actualiza en backend
- [ ] Rechazar con comentario ? se guarda en backend
- [ ] Solicitud aprobada/rechazada pasa a Historial
- [ ] Colaborador ve el estado actualizado en su pantalla

---

## ?? FASE 14: Conectar "Mis Colillas" con Backend Real y PDF - 2 horas

### ?? Prompt para Copilot

```markdown
Necesito conectar "Mis Colillas" con backend real y generar PDFs.

**Contexto Backend**:
- Endpoint: `GET /api/payslips/my` ? lista de colillas del colaborador
- Endpoint: `GET /api/payslips/{uuid}/pdf` ? descarga PDF de la colilla

**Requisitos Frontend**:

1. Actualizar `Pages/Employee/MisColillas.razor`:
   - Cargar colillas desde `GET /api/payslips/my`
   - Eliminar datos MOCK
   
2. Implementar descarga de PDF:
   - Botón "Descargar PDF":
     - Llamar a `GET /api/payslips/{uuid}/pdf`
     - Descargar archivo usando JSInterop:
       ```csharp
       await JSRuntime.InvokeVoidAsync("downloadFile", fileName, base64Content);
       ```
   - Crear `wwwroot/js/fileDownload.js`:
     ```javascript
     window.downloadFile = function(filename, base64) {
         const link = document.createElement('a');
         link.href = 'data:application/pdf;base64,' + base64;
         link.download = filename;
         link.click();
     };
     ```

3. Si backend NO tiene endpoint de PDF aún, guíame para crearlo:
   - Instalar NuGet: `QuestPDF`
   - Crear endpoint `GET /api/payslips/{uuid}/pdf`
   - Generar PDF con QuestPDF
   - Retornar `File(pdfBytes, "application/pdf", fileName)`

**Requisitos Backend (si no existe)**:

Crear endpoint en `PayslipEndpoints.cs`:

```csharp
app.MapGet("/api/payslips/{uuid}/pdf", async (Guid uuid, DbContext db) =>
{
    var payslip = await db.Payslips
        .Include(p => p.Employee)
        .FirstOrDefaultAsync(p => p.Uuid == uuid);
    
    if (payslip == null)
        return Results.NotFound();
    
    var pdfBytes = GeneratePayslipPdf(payslip);
    var fileName = $"colilla_{payslip.Year}_{payslip.Month}_P{payslip.Period}.pdf";
    
    return Results.File(pdfBytes, "application/pdf", fileName);
})
.RequireAuthorization();

byte[] GeneratePayslipPdf(Payslip payslip)
{
    var document = Document.Create(container =>
    {
        container.Page(page =>
        {
            page.Margin(40);
            
            // Header
            page.Header().Text($"Colilla de Pago - {payslip.Employee.Name}")
                .FontSize(20).Bold();
            
            // Contenido
            page.Content().Column(column =>
            {
                column.Item().Text($"Período: {payslip.Month}/{payslip.Year} - Quincena {payslip.Period}");
                column.Item().Text($"Fecha Emisión: {payslip.IssueDate:dd/MM/yyyy}");
                
                // Tabla de ingresos
                column.Item().Text("INGRESOS").FontSize(14).Bold();
                column.Item().Text($"Salario Base: ?{payslip.BaseSalary:N2}");
                column.Item().Text($"Horas Extra: ?{payslip.Overtime:N2}");
                column.Item().Text($"Bonificaciones: ?{payslip.Bonuses:N2}");
                column.Item().Text($"Total Bruto: ?{payslip.GrossSalary:N2}").Bold();
                
                // Tabla de deducciones
                column.Item().Text("DEDUCCIONES").FontSize(14).Bold();
                column.Item().Text($"CCSS: ?{payslip.SocialSecurity:N2}");
                column.Item().Text($"Impuesto Renta: ?{payslip.IncomeTax:N2}");
                column.Item().Text($"Otras: ?{payslip.OtherDeductions:N2}");
                column.Item().Text($"Total Deducciones: ?{payslip.TotalDeductions:N2}").Bold();
                
                // Neto
                column.Item().Text($"NETO A PAGAR: ?{payslip.NetSalary:N2}")
                    .FontSize(18).Bold().FontColor("#0C226F");
            });
        });
    });
    
    return document.GeneratePdf();
}
```

Por favor:
1. Si backend NO tiene endpoint de PDF, créalo primero
2. Luego actualiza frontend para consumirlo
```

### ? Resultado Esperado

- ? Backend genera PDFs con QuestPDF
- ? Frontend descarga PDFs correctamente
- ? PDF tiene formato profesional

### ?? Checklist de Verificación

- [ ] Backend compila con QuestPDF
- [ ] Endpoint `/api/payslips/{uuid}/pdf` responde
- [ ] Frontend descarga el PDF
- [ ] PDF se abre correctamente
- [ ] PDF tiene todos los datos: bruto, deducciones, neto
- [ ] Nombre de archivo es descriptivo

---

## ?? FASE 15: Notificaciones Derivadas desde Backend - 2 horas

### ?? Prompt para Copilot

```markdown
Necesito implementar el sistema de notificaciones derivadas (sin tabla en BD).

**Contexto**:
- NO hay tabla de notificaciones en BD
- Las notificaciones se generan dinámicamente desde:
  - Solicitudes (nuevas, aprobadas, rechazadas)
  - Colillas (disponibles)
  - Aprobaciones (para director)
- Estado "leído/no leído" se guarda en localStorage del frontend

**Requisitos Backend**:

Crear endpoint `GET /api/notifications/feed`:

```csharp
app.MapGet("/api/notifications/feed", async (ClaimsPrincipal user, DbContext db) =>
{
    var accountUuid = user.GetAccountUuid();
    var roleUuid = user.GetRoleUuid();
    
    var notifications = new List<NotificationDTO>();
    
    // Si es Colaborador
    if (roleUuid == RoleConstants.Colaborador)
    {
        // Solicitudes propias recientes (últimos 30 días)
        var requests = await db.Requests
            .Where(r => r.EmployeeUuid == accountUuid)
            .Where(r => r.UpdatedAt >= DateTime.UtcNow.AddDays(-30))
            .OrderByDescending(r => r.UpdatedAt)
            .Take(20)
            .ToListAsync();
        
        foreach (var req in requests)
        {
            notifications.Add(new NotificationDTO
            {
                Id = $"request:{req.Uuid}:{req.Status}",
                Type = "Solicitud",
                Title = $"Solicitud de {req.Type}",
                Message = req.Status == "Aprobada" 
                    ? "Tu solicitud fue aprobada" 
                    : req.Status == "Rechazada"
                    ? "Tu solicitud fue rechazada"
                    : "Tu solicitud está pendiente",
                CreatedAt = req.UpdatedAt,
                Link = "/mis-solicitudes"
            });
        }
        
        // Colillas disponibles (últimas 3)
        var payslips = await db.Payslips
            .Where(p => p.EmployeeUuid == accountUuid)
            .Where(p => p.Status == "Disponible")
            .OrderByDescending(p => p.IssueDate)
            .Take(3)
            .ToListAsync();
        
        foreach (var ps in payslips)
        {
            notifications.Add(new NotificationDTO
            {
                Id = $"payslip:{ps.Uuid}:available",
                Type = "Colilla",
                Title = "Colilla disponible",
                Message = $"{ps.Month}/{ps.Year} - Quincena {ps.Period}",
                CreatedAt = ps.IssueDate,
                Link = "/mis-colillas"
            });
        }
    }
    
    // Si es Director
    if (roleUuid == RoleConstants.Director)
    {
        var departmentUuid = user.GetDepartmentUuid();
        
        // Solicitudes pendientes de su departamento
        var pendingRequests = await db.Requests
            .Include(r => r.Employee)
            .Where(r => r.Employee.DepartmentUuid == departmentUuid)
            .Where(r => r.Status == "Pendiente")
            .OrderByDescending(r => r.CreatedAt)
            .Take(20)
            .ToListAsync();
        
        foreach (var req in pendingRequests)
        {
            notifications.Add(new NotificationDTO
            {
                Id = $"approval:{req.Uuid}:pending",
                Type = "Aprobacion",
                Title = $"Nueva solicitud de {req.Employee.Name}",
                Message = $"{req.Type} - {req.StartDate:dd/MM/yyyy}",
                CreatedAt = req.CreatedAt,
                Link = "/aprobaciones"
            });
        }
    }
    
    return Results.Ok(notifications.OrderByDescending(n => n.CreatedAt));
})
.RequireAuthorization();
```

**Requisitos Frontend**:

1. Actualizar `Services/NotificationService.cs`:
   - Agregar método `LoadFromBackend()`:
     ```csharp
     public async Task LoadFromBackend()
     {
         var result = await _apiService.GetApiDataAsync<List<NotificationDTO>>("api/notifications/feed");
         if (result.IsSuccess)
         {
             _notifications = result.Data;
             NotifyStateChanged();
         }
     }
     ```
   - Método `GetUnreadCount()`:
     - Leer IDs leídos desde localStorage: `tfg.notifications.read.{accountUuid}`
     - Comparar con feed actual
     - Retornar count de no leídos

2. Actualizar `Pages/Shared/Notificaciones.razor`:
   - Eliminar datos MOCK
   - En `OnInitializedAsync()`: llamar a `NotificationService.LoadFromBackend()`
   - Click en notificación:
     - Marcar como leída (guardar ID en localStorage)
     - Navegar al link
   - Botón "Marcar todas como leídas":
     - Guardar todos los IDs en localStorage

3. Actualizar `Layout/MainLayout.razor`:
   - Campana:
     - Cargar notificaciones al iniciar
     - Actualizar badge con `GetUnreadCount()`
   - Dropdown:
     - Mostrar top 5 con `GetRecent(5)`

4. Auto-refresh (opcional):
   - Cada 30 segundos, llamar a `LoadFromBackend()`
   - Usar Timer en MainLayout

**Formato de ID estable**:
- Solicitud: `request:{uuid}:{status}`
- Colilla: `payslip:{uuid}:available`
- Aprobación: `approval:{uuid}:pending`

Por favor, crea/actualiza los archivos necesarios.
```

### ? Resultado Esperado

- ? Backend genera feed de notificaciones
- ? Frontend consume feed y muestra en campana
- ? Estado leído persiste en localStorage
- ? Auto-refresh funciona

### ?? Checklist de Verificación

- [ ] Endpoint `/api/notifications/feed` responde
- [ ] Colaborador ve notificaciones de sus solicitudes y colillas
- [ ] Director ve notificaciones de solicitudes pendientes
- [ ] Campana muestra badge con count correcto
- [ ] Click en notificación ? marca como leída
- [ ] Estado leído persiste al recargar
- [ ] Auto-refresh actualiza cada 30 segundos

---

## ?? RESUMEN DE FASES

| Fase | Título | Duración | Estado |
|------|--------|----------|--------|
| 0 | Setup Inicial (Manual) | 1-2h | ?? |
| 1 | Login Visual (MOCK) | 30min | ?? |
| 2 | Layouts y Navegación (MOCK) | 45min | ?? |
| 3 | Mis Solicitudes (MOCK) | 1h | ?? |
| 4 | Aprobaciones (MOCK) | 1h | ?? |
| 5 | Mis Colillas (MOCK) | 45min | ?? |
| 6 | Asistencia (MOCK) | 30min | ?? |
| 7 | Notificaciones (MOCK) | 30min | ?? |
| 8 | Campana en Topbar | 30min | ?? |
| 9 | Páginas RRHH (Placeholders) | 30min | ?? |
| 10 | Modo Demo | 45min | ?? |
| 11 | Login Real (Backend) | 1h | ?? |
| 12 | Mis Solicitudes Real | 1.5h | ?? |
| 13 | Aprobaciones Real | 1.5h | ?? |
| 14 | Colillas + PDF Real | 2h | ?? |
| 15 | Notificaciones Real | 2h | ?? |
| **TOTAL** | | **~16-18h** | |

---

## ?? ESTRATEGIA DE TRABAJO

### Día 1 (4-5 horas): Fundación Visual
- ? Fase 0: Setup
- ? Fase 1: Login MOCK
- ? Fase 2: Layouts
- ? Fase 3: Mis Solicitudes MOCK

**Resultado**: Sistema navegable con datos fake pero visualmente completo.

### Día 2 (4-5 horas): Más Pantallas MOCK
- ? Fase 4: Aprobaciones MOCK
- ? Fase 5: Colillas MOCK
- ? Fase 6: Asistencia MOCK
- ? Fase 7-9: Notificaciones y RRHH
- ? Fase 10: Modo Demo

**Resultado**: Todas las pantallas funcionando con datos MOCK. Sistema demostrable.

### Día 3 (4-5 horas): Conexión con Backend
- ? Fase 11: Login Real
- ? Fase 12: Mis Solicitudes Real
- ? Fase 13: Aprobaciones Real

**Resultado**: Funcionalidades principales conectadas con backend.

### Día 4 (4-5 horas): Features Avanzados
- ? Fase 14: PDFs de Colillas
- ? Fase 15: Notificaciones Real

**Resultado**: Sistema completo y funcional.

---

## ?? TIPS PARA TRABAJAR CON COPILOT

### ? HACER:
1. **Abrir archivos de contexto** antes de pedir ayuda
2. **Copiar código existente** en el prompt si es necesario
3. **Ser específico** con los requisitos
4. **Pedir código completo**, no snippets
5. **Verificar resultado** con el checklist
6. **Iterar** si algo no funciona (decirle qué falló)

### ? NO HACER:
1. No pedir múltiples fases a la vez
2. No asumir que Copilot sabe el contexto sin archivos abiertos
3. No saltar fases (ir en orden)
4. No mezclar MOCK con REAL en la misma fase

---

## ?? PLANTILLA DE PROMPT GENÉRICO

Para cualquier nueva funcionalidad:

```markdown
Necesito crear/actualizar [FUNCIONALIDAD].

**Contexto**:
- Sistema: [descripción breve]
- Namespace: FrontendTFG
- Ya tengo: [componentes/servicios disponibles]

**Archivos de contexto**:
```
[Copiar código relevante si es necesario]
```

**Requisitos**:

1. [Requisito 1 específico]
2. [Requisito 2 específico]
3. [...]

**Datos MOCK** (si aplica):
- [Describir datos de prueba]

**Backend** (si aplica):
- Endpoint: [URL]
- Request: [estructura]
- Response: [estructura]

**Estilos y UX**:
- [Requisitos de diseño]

**Manejo de errores**:
- [Casos de error a manejar]

Por favor, crea/actualiza los archivos necesarios con código completo.
```

---

## ?? ¡LISTO PARA EMPEZAR!

1. ? Completa la **Fase 0** manualmente
2. ?? Copia el prompt de **Fase 1** a Copilot
3. ? Verifica con el checklist
4. ?? Repite con cada fase

**Cada fase debería tomar entre 30 minutos y 2 horas**. Si algo tarda más, divide la fase en pasos más pequeños.

---

**Última actualización**: Guía progresiva para desarrollo con Copilot
**Versión**: 1.0
