# ?? GUÍA DE MIGRACIÓN Y ARQUITECTURA - Sistema de Gestión de Planilla (FrontendTFG)

## ?? Tabla de Contenidos
1. [Resumen Ejecutivo](#resumen-ejecutivo)
2. [Arquitectura del Proyecto Base](#arquitectura-del-proyecto-base)
3. [Componentes Reutilizables](#componentes-reutilizables)
4. [Servicios Core](#servicios-core)
5. [Sistema de Autenticación y Autorización](#sistema-de-autenticación-y-autorización)
6. [Archivos a Migrar](#archivos-a-migrar)
7. [Tareas Manuales Requeridas](#tareas-manuales-requeridas)
8. [Estructura del Nuevo Proyecto](#estructura-del-nuevo-proyecto)
9. [Instrucciones para Copilot](#instrucciones-para-copilot)
10. [Checklist de Implementación](#checklist-de-implementación)

---

## ?? Resumen Ejecutivo

Este documento proporciona una guía completa para replicar la arquitectura del proyecto **FrontendIntacoTransportistas** en un nuevo sistema de gestión de planilla (**FrontendTFG**). El proyecto base utiliza:

- **Framework**: Blazor WebAssembly (.NET 10)
- **Autenticación**: JWT con refresh tokens automáticos
- **Arquitectura**: Clean Components, Service Layer Pattern
- **UI**: Bootstrap 5 + componentes personalizados reutilizables
- **Estado**: SessionStorage + AuthenticationStateProvider
- **Comunicación**: SignalR para notificaciones en tiempo real

---

## ??? Arquitectura del Proyecto Base

### Estructura de Carpetas

```
FrontendIntacoTransportistas/
?
??? Components/              # Componentes reutilizables UI
?   ??? CustomSelect/        # Dropdown personalizado
?   ??? Icon/                # Sistema de iconos
?   ??? DataTable.razor      # Tabla con paginación/búsqueda/virtualización
?   ??? Pagination.razor     # Componente de paginación
?   ??? PageHeader.razor     # Encabezado de página
?   ??? StatusSwitch.razor   # Switch de estado
?   ??? ToastContainer.razor # Sistema de notificaciones toast
?
??? Layout/                  # Layouts de la aplicación
?   ??? MainLayout.razor     # Layout principal
?   ??? NavMenu.razor        # Menú de navegación por roles
?
??? Modals/                  # Modales reutilizables
?   ??? ConfirmDeleteModal.razor
?   ??? CreateUserModal.razor
?   ??? ...
?
??? Pages/                   # Páginas de la aplicación
?   ??? Login.razor
?   ??? Dashboard.razor
?   ??? ...
?
??? Providers/               # Proveedores de servicios
?   ??? CustomAuthStateProvider.cs    # Autenticación
?   ??? CookieDelegatingHandler.cs    # Manejo de cookies
?
??? Services/                # Servicios de negocio
?   ??? ApiService.cs        # Cliente HTTP con retry y refresh automático
?   ??? AccessTokenService.cs
?   ??? ToastService.cs
?   ??? ExcelService.cs
?   ??? FileUploadService.cs
?   ??? SignalRService.cs
?
??? Utils/                   # Utilidades y helpers
?   ??? RoleConstants.cs     # Constantes de roles (UUIDs)
?   ??? RolesHelper.cs       # Helpers de roles
?   ??? StatusHelper.cs      # Gestión de estados
?   ??? ModalNavigation.cs   # Navegación de modales
?   ??? CountryConstants.cs  # Constantes de países
?   ??? StringFormatter.cs   # Formateadores
?
??? Validations/             # Modelos de validación
?   ??? CreateUserValidationModel.cs
?
??? wwwroot/                 # Recursos estáticos
    ??? css/
    ??? Images/
    ??? appsettings.json
```

---

## ?? Componentes Reutilizables

### 1. **DataTable.razor** ??? (CRÍTICO - MIGRAR)

**Funcionalidad**:
- Tabla genérica con tipos `TItem`
- Paginación integrada
- Búsqueda/filtrado
- Virtualización para grandes datasets
- Estados vacíos personalizables
- Templates para header y rows

**Parámetros principales**:
```csharp
[Parameter] public IEnumerable<TItem> Items { get; set; }
[Parameter] public RenderFragment HeaderContent { get; set; }
[Parameter] public RenderFragment<TItem> RowContent { get; set; }
[Parameter] public string SearchTerm { get; set; }
[Parameter] public bool UsePagination { get; set; } = true;
[Parameter] public bool UseVirtualization { get; set; } = true;
[Parameter] public string EmptyTitle { get; set; }
[Parameter] public string EmptyMessage { get; set; }
```

**Uso típico**:
```razor
<DataTable TItem="EmployeeDTO"
           Items="@employees"
           SearchTerm="@searchTerm"
           EntityNamePlural="Empleados">
    <HeaderContent>
        <th>Nombre</th>
        <th>Email</th>
        <th>Acciones</th>
    </HeaderContent>
    <RowContent>
        <td>@context.Name</td>
        <td>@context.Email</td>
        <td><!-- Botones --></td>
    </RowContent>
</DataTable>
```

---

### 2. **Pagination.razor** ??? (CRÍTICO - MIGRAR)

**Funcionalidad**:
- Navegación por páginas
- Selector de elementos por página
- Botones primera/última/anterior/siguiente
- Responsive

**Parámetros**:
```csharp
[Parameter] public int CurrentPage { get; set; }
[Parameter] public int TotalItems { get; set; }
[Parameter] public int PageSize { get; set; }
[Parameter] public int[] PageSizeOptions { get; set; }
[Parameter] public EventCallback<int> OnPageChanged { get; set; }
[Parameter] public EventCallback<int> OnPageSizeChanged { get; set; }
```

---

### 3. **CustomSelect.razor** ??? (CRÍTICO - MIGRAR)

**Funcionalidad**:
- Dropdown personalizado genérico
- Búsqueda integrada
- Templates personalizables
- Multi-select opcional
- Navegación por teclado

**Características**:
- Tipado fuerte con `TValue`
- Opciones con modelo `CustomSelectModel<TValue>`
- Clearable, Disabled, Required
- Renderización personalizada de opciones

---

### 4. **ToastContainer.razor + ToastService.cs** ??? (CRÍTICO - MIGRAR)

**Funcionalidad**:
- Sistema de notificaciones toast
- Tipos: Success, Error, Warning, Info
- Auto-hide configurable
- Posicionamiento fijo (bottom-right)

**Uso**:
```csharp
@inject IToastService ToastService

// En código
ToastService.Success("Operación exitosa");
ToastService.Error("Error al guardar", 5000);
```

---

### 5. **Icon.razor** ?? (RECOMENDADO - MIGRAR)

**Funcionalidad**:
- Componente de iconos SVG
- Catálogo centralizado en `IconNames.cs`
- Colores y tamaños personalizables

**Uso**:
```razor
<Icon Name="@IconNames.User" Width="24" Height="24" Color="#008E95" />
```

---

### 6. **StatusSwitch.razor** ?? (RECOMENDADO - MIGRAR)

**Funcionalidad**:
- Switch para activar/desactivar estados
- Validación de transiciones de estado
- Confirmación antes de cambiar
- Integración con `StatusController`

---

### 7. **ConfirmDeleteModal.razor** ?? (RECOMENDADO - MIGRAR)

**Funcionalidad**:
- Modal de confirmación para eliminaciones
- Textos personalizables
- Estado de carga
- Callbacks para confirmar/cancelar

---

### 8. **PageHeader.razor** ? (OPCIONAL)

**Funcionalidad**:
- Encabezado consistente para páginas
- Título + búsqueda + botón de acción

---

## ?? Servicios Core

### 1. **ApiService.cs** ??? (CRÍTICO - MIGRAR)

**Responsabilidades**:
- Cliente HTTP centralizado
- Manejo automático de tokens JWT
- Refresh automático en 401
- Retry logic
- CRUD genérico

**Métodos principales**:
```csharp
public async Task<ApiResult<T>> GetApiDataAsync<T>(string endpoint)
public async Task<ApiResult<T>> PostApiDataAsync<T>(string endpoint, object data)
public async Task<ApiResult<T>> PutApiDataAsync<T>(string endpoint, object data)
public async Task<ApiResult<T>> PatchApiDataAsync<T>(string endpoint)
public async Task<(bool, string)> DeleteApiDataAsync(string endpoint)
```

**Características clave**:
- Manejo de `CancellationToken`
- Semáforo para evitar múltiples refreshes concurrentes
- Navegación automática a login en token expirado
- Headers de autorización automáticos

---

### 2. **CustomAuthStateProvider.cs** ??? (CRÍTICO - MIGRAR)

**Responsabilidades**:
- Proveedor de estado de autenticación
- Almacenamiento en SessionStorage
- Manejo de claims (Name, Role, Email, UserUuid)
- Notificación de cambios de autenticación

**Métodos principales**:
```csharp
public override Task<AuthenticationState> GetAuthenticationStateAsync()
public async Task SetCurrentUser(Guid userUuid, string userName, ...)
public async Task<LoginResponse> getCurrentUser()
public async Task NotifyUserAuthentication()
public async Task MarkUserAsLoggedOut()
```

---

### 3. **AccessTokenService.cs** ??? (CRÍTICO - MIGRAR)

**Responsabilidades**:
- Gestión de tokens JWT
- Verificación de expiración
- Almacenamiento en SessionStorage

**Interfaz**:
```csharp
public interface IAccessTokenService
{
    Task<string?> GetAccessTokenAsync();
    Task SetAccessTokenAsync(string token, DateTime expiration);
    Task ClearAccessTokenAsync();
    Task<bool> IsAccessTokenExpiredAsync();
}
```

---

### 4. **ToastService.cs** ??? (CRÍTICO - MIGRAR)

**Responsabilidades**:
- Sistema de notificaciones en memoria
- Eventos para mostrar/ocultar toasts
- Tipado fuerte para tipos de toast

---

### 5. **SignalRService.cs** ?? (RECOMENDADO - MIGRAR SI USAS NOTIFICACIONES EN TIEMPO REAL)

**Responsabilidades**:
- Conexión a hub SignalR
- Notificaciones en tiempo real
- Reconexión automática
- Event handlers para mensajes

**Características**:
- Singleton lifetime
- Lazy initialization
- Token automático en conexión
- Listeners personalizables

---

### 6. **ExcelService.cs** ? (OPCIONAL - MIGRAR SI NECESITAS EXPORTAR A EXCEL)

**Responsabilidades**:
- Exportación a Excel usando ClosedXML
- Descarga automática en navegador

---

### 7. **FileUploadService.cs** ? (OPCIONAL)

**Responsabilidades**:
- Subida de archivos multipart
- Progress tracking

---

## ?? Sistema de Autenticación y Autorización

### Flujo de Autenticación

```
1. Usuario ingresa credenciales en Login.razor
   ?
2. POST a /api/auth/login
   ?
3. Backend devuelve LoginResponse con JWT + RefreshToken (cookie)
   ?
4. AccessTokenService guarda token en SessionStorage
   ?
5. CustomAuthStateProvider crea claims y notifica cambio
   ?
6. App.razor detecta autenticación y muestra MainLayout
   ?
7. ApiService incluye token en todas las peticiones
   ?
8. Si token expira (401), ApiService llama a RefreshTokenAsync
   ?
9. Si refresh falla, redirige a /auth
```

### Autorización por Roles

**RoleConstants.cs**:
```csharp
public static class RoleConstants
{
    public const string RRHH = "019b6cd2-d134-765f-be73-0102b05d4686";
    public const string Director = "019b6ccb-2ae4-79fe-afbf-7edd58a906cd";
    public const string Admin = "019b6ccb-71f7-7cd3-9ff7-8a77b68682e7";
    public const string Colaborador = "019b6cd4-8d9b-7909-8343-e435b624624c";
}
```

**Políticas en Program.cs**:
```csharp
builder.Services.AddAuthorizationCore(options =>
{
    options.AddPolicy("IsEmployee", policy =>
        policy.RequireRole(RoleConstants.Colaborador));

    options.AddPolicy("IsDirector", policy =>
        policy.RequireRole(RoleConstants.Director));

    options.AddPolicy("IsHR", policy =>
        policy.RequireRole(RoleConstants.RRHH));

    options.AddPolicy("IsAdmin", policy =>
        policy.RequireRole(RoleConstants.Admin));
});
```

**Uso en componentes**:
```razor
<AuthorizeView Policy="IsEmployee">
    <Authorized>
        <!-- Contenido para colaboradores -->
    </Authorized>
    <NotAuthorized>
        <p>No autorizado</p>
    </NotAuthorized>
</AuthorizeView>
```

**Uso en páginas**:
```razor
@page "/mis-solicitudes"
@attribute [Authorize(Policy = "IsEmployee")]
```

---

## ?? Archivos a Migrar

### ? CRÍTICOS (Migrar primero)

#### **1. Servicios Core**
- ? `Services/ApiService.cs` - Cliente HTTP con retry
- ? `Services/AccessTokenService.cs` - Gestión de tokens
- ? `Services/ToastService.cs` - Notificaciones
- ? `Interface/IAccessTokenService.cs` - Interfaz de tokens

#### **2. Proveedores de Autenticación**
- ? `Providers/CustomAuthStateProvider.cs` - Estado de autenticación
- ? `Providers/CookieDelegatingHandler.cs` - Manejo de cookies

#### **3. Componentes UI Core**
- ? `Components/DataTable.razor` - Tabla genérica
- ? `Components/Pagination.razor` - Paginación
- ? `Components/ToastContainer.razor` - Contenedor de toasts
- ? `Components/CustomSelect/CustomSelect.razor` - Dropdown
- ? `Components/CustomSelect/CustomSelectModel.cs` - Modelo de dropdown

#### **4. Layouts Base**
- ? `Layout/MainLayout.razor` - Layout principal (adaptar)
- ? `Layout/NavMenu.razor` - Menú (reescribir para roles TFG)

#### **5. Utilidades**
- ? `Utils/RoleConstants.cs` - Constantes de roles (CAMBIAR UUIDs)
- ? `Utils/RolesHelper.cs` - Helpers de roles
- ? `Utils/ModalNavigation.cs` - Navegación de modales

#### **6. Archivos de Configuración**
- ? `_Imports.razor` - Imports globales (adaptar)
- ? `App.razor` - Componente raíz (adaptar)
- ? `Program.cs` - Configuración de servicios (adaptar)
- ? `wwwroot/appsettings.json` - Configuración (cambiar ConnectionApi)

---

### ?? RECOMENDADOS (Migrar después)

#### **1. Componentes UI Adicionales**
- ?? `Components/Icon/Icon.razor` - Sistema de iconos
- ?? `Components/Icon/IconNames.cs` - Catálogo de iconos
- ?? `Components/PageHeader.razor` - Encabezado de página
- ?? `Components/StatusSwitch.razor` - Switch de estado

#### **2. Modales Genéricos**
- ?? `Modals/ConfirmDeleteModal.razor` - Confirmación de eliminación
- ?? `Modals/RedirectToLogin.razor` - Redirección a login

#### **3. Servicios Adicionales**
- ?? `Services/SignalRService.cs` - Notificaciones en tiempo real (si lo usas)
- ?? `Services/ExcelService.cs` - Exportación a Excel (si lo necesitas)

#### **4. Helpers**
- ?? `Utils/StatusHelper.cs` - Si usas gestión de estados similares
- ?? `Utils/StringFormatter.cs` - Formateadores de strings

---

### ? OPCIONALES (Evaluar necesidad)

- ? `Services/FileUploadService.cs` - Subida de archivos
- ? `Utils/CountryConstants.cs` - Constantes de países
- ? `Utils/CountriesHelper.cs` - Helpers de países
- ? `Utils/FormStatusHelper.cs` - Si tu sistema tiene formularios similares

---

### ?? ESTILOS (Migrar y adaptar)

- ? `wwwroot/css/app.css` - **MIGRAR COMPLETO** (tiene estilos base, botones, forms, tables)
- ? `wwwroot/css/dragula.css` - Solo si usas drag & drop

**Adaptaciones de branding en `app.css`**:
```css
/* CAMBIAR DE: */
.btn-primary {
    background-color: #008E95;  /* Color Intaco */
}

/* A: */
.btn-primary {
    background-color: #0C226F;  /* Color Kai Construcciones */
}

/* Variables CSS a agregar */
:root {
    --primary-color: #0C226F;
    --secondary-color: #5D6B9F;
    --light-color: #B0BCDE;
    --white-color: #FCFEFE;
}
```

---

### ?? DEPENDENCIAS (Agregar a .csproj)

```xml
<PackageReference Include="Blazored.SessionStorage" Version="2.4.0" />
<PackageReference Include="Microsoft.AspNetCore.Components.Authorization" Version="10.0.2" />
<PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly" Version="10.0.2" />
<PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly.Authentication" Version="10.0.2" />
<PackageReference Include="Microsoft.AspNetCore.SignalR.Client" Version="10.0.2" />
<PackageReference Include="Microsoft.AspNetCore.WebUtilities" Version="10.0.2" />
<PackageReference Include="ClosedXML" Version="0.105.0" /> <!-- Si usas Excel -->
<PackageReference Include="QuestPDF" Version="..." /> <!-- Para PDFs de colillas -->
```

---

## ??? Tareas Manuales Requeridas

### 1. **Crear Proyecto Base** ?? 15 min
```bash
dotnet new blazorwasm -n FrontendTFG -f net10.0
cd FrontendTFG
dotnet add package Blazored.SessionStorage
dotnet add package Microsoft.AspNetCore.Components.Authorization
dotnet add package Microsoft.AspNetCore.SignalR.Client
# ... resto de paquetes
```

---

### 2. **Crear Estructura de Carpetas** ?? 5 min
```bash
mkdir Components
mkdir Components/CustomSelect
mkdir Components/Icon
mkdir Layout
mkdir Modals
mkdir Pages
mkdir Providers
mkdir Services
mkdir Utils
mkdir Validations
mkdir wwwroot/css
mkdir wwwroot/Images
mkdir wwwroot/assets
```

---

### 3. **Configurar Roles Reales** ?? 10 min

**IMPORTANTE**: Los UUIDs de roles DEBEN coincidir exactamente con los de tu base de datos.

En `Utils/RoleConstants.cs`:
```csharp
namespace FrontendTFG.Utils;

public static class RoleConstants
{
    // ?? COPIAR ESTOS UUIDs EXACTAMENTE DESDE TU BD
    public const string RRHH = "019b6cd2-d134-765f-be73-0102b05d4686";
    public const string Director = "019b6ccb-2ae4-79fe-afbf-7edd58a906cd";
    public const string Admin = "019b6ccb-71f7-7cd3-9ff7-8a77b68682e7";
    public const string Colaborador = "019b6cd4-8d9b-7909-8343-e435b624624c";
}
```

**Verificación**:
```sql
-- Ejecutar en tu BD para obtener UUIDs reales
SELECT RoleUuid, RoleName FROM Roles;
```

---

### 4. **Configurar appsettings.json** ?? 2 min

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

---

### 5. **Agregar Logo de la Empresa** ?? 5 min

1. Colocar logo en `wwwroot/assets/logo.png`
2. Actualizar en `MainLayout.razor`:
```razor
<img src="/assets/logo.png" alt="Kai Construcciones" height="50" />
```

---

### 6. **Configurar Paleta de Colores** ?? 15 min

En `wwwroot/css/app.css`, agregar al inicio:

```css
:root {
    --primary-color: #0C226F;
    --secondary-color: #5D6B9F;
    --light-color: #B0BCDE;
    --white-color: #FCFEFE;
    --danger-color: #dc3545;
    --success-color: #28a745;
}

.btn-primary {
    background-color: var(--primary-color);
    border-color: var(--primary-color);
}

.btn-primary:hover {
    background-color: var(--secondary-color);
    border-color: var(--secondary-color);
}

.text-primary {
    color: var(--primary-color) !important;
}

.bg-primary {
    background-color: var(--primary-color) !important;
}
```

---

### 7. **Crear Proyecto de DTOs Compartido** ?? 20 min

Si tu backend ya tiene DTOs, crea un proyecto compartido:

```bash
dotnet new classlib -n TFG.Shared -f net10.0
dotnet add FrontendTFG reference TFG.Shared
dotnet add ApiBackend reference TFG.Shared
```

Mueve los DTOs necesarios:
- LoginDTO, LoginResponse
- UserDTO, EmployeeDTO
- RequestDTO, PayslipDTO, etc.

---

### 8. **Configurar SignalR Hub (Backend)** ?? 30 min

En tu backend, crear:

```csharp
// Hubs/NotificationsHub.cs
public class NotificationsHub : Hub
{
    public async Task JoinUserGroup(string accountUuid)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{accountUuid}");
    }

    public async Task SendNotificationToUser(string accountUuid, object notification)
    {
        await Clients.Group($"user_{accountUuid}").SendAsync("ReceiveNotification", notification);
    }
}
```

En `Program.cs` del backend:
```csharp
app.MapHub<NotificationsHub>("/notificationHub");
```

---

### 9. **Verificar Endpoints del Backend** ?? Variable

Asegúrate de que tu backend tenga estos endpoints:

```
? POST /api/auth/login
? POST /api/auth/refresh
? POST /api/auth/logout
? GET  /api/notifications/feed
? GET  /api/requests/my
? POST /api/requests/vacation
? POST /api/requests/permission
? GET  /api/approvals/pending
? POST /api/approvals/{uuid}/approve
? GET  /api/payslips/my
? GET  /api/payslips/{uuid}/pdf
```

---

### 10. **Configurar Variables de Entorno** ?? 5 min

Crear `Properties/launchSettings.json`:

```json
{
  "profiles": {
    "FrontendTFG": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "inspectUri": "{wsProtocol}://{url.hostname}:{url.port}/_framework/debug/ws-proxy?browser={browserInspectUri}",
      "applicationUrl": "https://localhost:5001;http://localhost:5000",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

---

## ??? Estructura del Nuevo Proyecto (FrontendTFG)

```
FrontendTFG/
?
??? Components/                    # ? MIGRAR COMPONENTES CORE
?   ??? CustomSelect/
?   ?   ??? CustomSelect.razor    # Dropdown personalizado
?   ?   ??? CustomSelectModel.cs  # Modelo de opciones
?   ??? Icon/
?   ?   ??? Icon.razor            # Componente de iconos
?   ?   ??? IconNames.cs          # Catálogo de iconos (adaptar)
?   ??? DataTable.razor           # Tabla genérica
?   ??? Pagination.razor          # Paginación
?   ??? ToastContainer.razor      # Notificaciones toast
?   ??? PageHeader.razor          # Encabezado de página
?
??? Layout/                        # ? MIGRAR Y ADAPTAR
?   ??? MainLayout.razor          # Layout principal + topbar
?   ??? NavMenu.razor             # Menú por roles (reescribir)
?
??? Modals/                        # ?? CREAR NUEVOS
?   ??? ConfirmDeleteModal.razor  # Migrado
?   ??? CreateRequestModal.razor  # Nuevo para solicitudes
?   ??? ViewPayslipModal.razor    # Nuevo para colillas
?
??? Pages/                         # ?? CREAR PÁGINAS NUEVAS
?   ??? Login.razor               # Migrado (adaptar)
?   ??? Dashboard.razor           # Nuevo
?   ??? Employee/                 # Páginas de colaborador
?   ?   ??? MisSolicitudes.razor
?   ?   ??? NuevaSolicitud.razor
?   ?   ??? MisColillas.razor
?   ?   ??? Asistencia.razor
?   ??? Director/                 # Páginas de director
?   ?   ??? Aprobaciones.razor
?   ?   ??? Dashboard.razor
?   ??? RRHH/                     # Páginas de RRHH
?   ?   ??? Nomina.razor
?   ?   ??? Aguinaldo.razor
?   ?   ??? Liquidacion.razor
?   ?   ??? Mantenimientos.razor
?   ?   ??? Reportes.razor
?   ?   ??? Seguridad.razor
?   ??? Shared/
?       ??? Notificaciones.razor
?
??? Providers/                     # ? MIGRAR
?   ??? CustomAuthStateProvider.cs     # Con cambios para demo mode
?   ??? CookieDelegatingHandler.cs    # Sin cambios
?
??? Services/                      # ? MIGRAR + ?? CREAR NUEVOS
?   ??? ApiService.cs             # Migrado
?   ??? AccessTokenService.cs     # Migrado
?   ??? ToastService.cs           # Migrado
?   ??? SignalRService.cs         # Migrado
?   ??? DemoModeService.cs        # ?? NUEVO - Demo mode
?   ??? NotificationsService.cs   # ?? NUEVO - Gestión de notificaciones
?
??? Utils/                         # ? MIGRAR Y ADAPTAR
?   ??? RoleConstants.cs          # ?? CAMBIAR UUIDs
?   ??? RolesHelper.cs            # Adaptar para 4 roles
?   ??? ModalNavigation.cs        # Migrado
?   ??? PayrollPeriodHelper.cs    # ?? NUEVO - Cálculo quincenal
?   ??? CutoffValidator.cs        # ?? NUEVO - Validación 24h cutoff
?
??? Validations/                   # ?? CREAR NUEVOS
?   ??? CreateRequestValidationModel.cs
?   ??? ...
?
??? wwwroot/
?   ??? css/
?   ?   ??? app.css               # ? MIGRAR Y ADAPTAR colores
?   ??? assets/
?   ?   ??? logo.png              # ?? Logo de Kai Construcciones
?   ??? appsettings.json          # ?? Cambiar ConnectionApi
?
??? _Imports.razor                 # ? MIGRAR Y ADAPTAR
??? App.razor                      # ? MIGRAR Y ADAPTAR
??? Program.cs                     # ? MIGRAR Y ADAPTAR
```

---

## ?? Instrucciones para Copilot

### Contexto del Proyecto

```markdown
# CONTEXTO DEL PROYECTO

Este es un sistema de gestión de planilla quincenal (FrontendTFG) construido con:
- **Framework**: Blazor WebAssembly (.NET 10)
- **Backend**: ApiBackend (ASP.NET Core Minimal APIs)
- **BD**: SQL Server (schema fijo, no se puede modificar)
- **Autenticación**: JWT + refresh tokens en cookies
- **UI**: Bootstrap 5 + componentes reutilizables migrados de FrontendIntacoTransportistas

## Roles del Sistema

**RRHH**: UUID `019b6cd2-d134-765f-be73-0102b05d4686`
- Gestión de nómina, aguinaldo, liquidación
- Mantenimientos, reportes, seguridad

**Director de Departamento**: UUID `019b6ccb-2ae4-79fe-afbf-7edd58a906cd`
- Aprobaciones de solicitudes (solo su departamento)
- Dashboard de su equipo

**Admin**: UUID `019b6ccb-71f7-7cd3-9ff7-8a77b68682e7`
- Acceso completo (hereda permisos de RRHH)

**Colaborador**: UUID `019b6cd4-8d9b-7909-8343-e435b624624c`
- Mis solicitudes (vacaciones, permisos, incapacidades, horas extra)
- Mis colillas
- Asistencia

## Reglas de Negocio

1. **Período Quincenal**:
   - Periodo 1: día 1-15
   - Periodo 2: día 16-último día del mes

2. **Cutoff de 24 horas**:
   - Solicitudes solo se permiten hasta 24h antes del cierre del período actual
   - Si `nowUtc > periodEndUtc - 24h` ? bloquear con error claro

3. **Aprobaciones**:
   - Solo Director puede aprobar/denegar
   - Director solo ve solicitudes de su propio departamento

4. **Notificaciones**:
   - No hay tabla de notificaciones en BD
   - Se derivan desde solicitudes/colillas/planilla
   - Estado leído se guarda en localStorage

5. **Colillas**:
   - Obligatorias como PDF descargable
   - Desglose: salario base, extras, deducciones, bruto, neto

6. **Modo Demo** (solo frontend):
   - Switch en topbar para probar roles sin login real
   - Selector de rol + departamento (para director)
   - Estado en localStorage

## Convenciones de Código

- **Código en inglés**: clases, archivos, métodos, variables
- **UI en español**: cualquier texto visible para el usuario
- **Namespaces**: `FrontendTFG.*`
- **Paleta corporativa**:
  ```css
  --primary-color: #0C226F
  --secondary-color: #5D6B9F
  --light-color: #B0BCDE
  --white-color: #FCFEFE
  ```

## Arquitectura Migrada de FrontendIntacoTransportistas

- ? `ApiService.cs`: Cliente HTTP con retry automático y refresh de tokens
- ? `CustomAuthStateProvider.cs`: Gestión de autenticación con claims
- ? `DataTable.razor`: Tabla genérica con paginación/búsqueda/virtualización
- ? `ToastService.cs`: Sistema de notificaciones toast
- ? `SignalRService.cs`: Notificaciones en tiempo real

## Backend (ApiBackend)

- ?? **NO CAMBIAR DB SCHEMA**: Prohibido crear/modificar tablas, columnas, índices
- ? **SOLO AGREGAR**: Nuevos endpoints, DTOs, servicios, validaciones
- ? Endpoints existentes no deben modificarse
```

---

### Prompt Inicial para Copilot

```markdown
Hola Copilot, estoy trabajando en el proyecto FrontendTFG, un sistema de gestión de planilla quincenal 
construido con Blazor WebAssembly (.NET 10).

He migrado la arquitectura base del proyecto FrontendIntacoTransportistas, incluyendo:
- ApiService con retry automático
- CustomAuthStateProvider para autenticación JWT
- Componentes reutilizables (DataTable, Pagination, ToastContainer, CustomSelect)
- Sistema de roles con 4 perfiles: RRHH, Director, Admin, Colaborador

**Contexto del sistema:**

1. **Roles y UUIDs**:
   - RRHH: `019b6cd2-d134-765f-be73-0102b05d4686`
   - Director: `019b6ccb-2ae4-79fe-afbf-7edd58a906cd`
   - Admin: `019b6ccb-71f7-7cd3-9ff7-8a77b68682e7`
   - Colaborador: `019b6cd4-8d9b-7909-8343-e435b624624c`

2. **Reglas de negocio**:
   - Planilla quincenal (1-15 y 16-fin de mes)
   - Cutoff de 24h para solicitudes
   - Director solo aprueba su departamento
   - Notificaciones derivadas de BD (sin tabla propia)
   - Colillas obligatorias como PDF

3. **Convenciones**:
   - Código en inglés, UI en español
   - Paleta corporativa: Primary #0C226F, Secondary #5D6B9F
   - Namespace base: `FrontendTFG.*`

4. **Arquitectura**:
   - Backend ya tiene endpoints base (analizar y extender si es necesario)
   - DB schema fijo (no se puede modificar)
   - Modo Demo implementado para probar roles sin login

**Necesito ayuda con:** [DESCRIBE TU TAREA AQUÍ]

Por favor, mantén la consistencia con la arquitectura migrada y las convenciones del proyecto.
```

---

### Prompts Específicos por Tarea

#### **Para crear una nueva página:**
```markdown
Necesito crear la página "Mis Solicitudes" para el rol Colaborador.

Requisitos:
- Ruta: `/mis-solicitudes`
- Policy: `IsEmployee`
- Usar componente `DataTable` con paginación
- Mostrar: tipo de solicitud, fecha, estado (Pendiente/Aprobada/Rechazada), acciones
- Filtros: por tipo, estado, rango de fechas
- Botón "Nueva Solicitud"
- Integrar con `GET /api/requests/my`

Por favor, crea:
1. `Pages/Employee/MisSolicitudes.razor`
2. Usar `ApiService` para llamar al endpoint
3. Manejar estados de carga y errores con `ToastService`
4. UI en español, código en inglés
```

#### **Para implementar el Modo Demo:**
```markdown
Necesito implementar el Modo Demo para probar roles sin login real.

Requisitos:
1. Crear `Services/DemoModeService.cs`:
   - Guardar en localStorage: `demo.enabled`, `demo.roleUuid`, `demo.departmentUuid`, `demo.accountUuid`
   - Métodos: `EnableDemo()`, `DisableDemo()`, `IsEnabled()`, `GetDemoRole()`, etc.

2. Modificar `Providers/CustomAuthStateProvider.cs`:
   - Si demo está enabled ? usuario fake con claims:
     - `ClaimTypes.Name = "Usuario Demo"`
     - `ClaimTypes.Role = demo.roleUuid`
     - Claims custom: `DepartmentUuid`, `AccountUuid`
   - Si demo disabled ? usar JWT real

3. Agregar UI en `Layout/MainLayout.razor` (topbar):
   - Switch ON/OFF
   - Dropdown de roles (Admin/RRHH/Director/Colaborador)
   - Dropdown de departamento (solo si rol=Director)
   - Botón "Aplicar" ? refrescar con `NotifyAuthenticationStateChanged()`

Código en inglés, UI en español. Usar estilos Bootstrap.
```

#### **Para validar Cutoff de 24h:**
```markdown
Necesito crear el helper para validar el cutoff de 24 horas antes del cierre del período quincenal.

Requisitos:
1. Crear `Utils/PayrollPeriodHelper.cs`:
   - Método `GetCurrentPeriod(DateTime date)` ? retorna período 1 o 2
   - Método `GetPeriodEndDate(DateTime date)` ? retorna fecha de cierre del período
   - Método `ValidateCutoff(DateTime now)` ? retorna (bool isValid, string errorMessage)
   - Si `now > periodEnd - 24h` ? false + mensaje en español

2. Usar en formularios de solicitudes para bloquear creación/modificación

Código en inglés, mensajes en español.
```

#### **Para implementar notificaciones derivadas:**
```markdown
Necesito implementar el sistema de notificaciones sin tabla en BD.

Frontend:
1. Crear `Services/NotificationsService.cs`:
   - Llamar `GET /api/notifications/feed`
   - Guardar IDs leídos en localStorage: `tfg.notifications.read.{accountUuid}`
   - Calcular `unreadCount` comparando feed vs readIds
   - Método `MarkAsRead(notificationId)`
   - Método `MarkAllAsRead()`

2. Agregar campana en `MainLayout.razor`:
   - Badge con unread count
   - Dropdown con top 5
   - Link "Ver todas" ? `/notificaciones`

3. Crear página `/notificaciones`:
   - Lista completa filtrable
   - Botón "Marcar todas como leídas"

Backend:
Crear endpoint `GET /api/notifications/feed`:
- Identificar usuario y rol desde JWT
- Generar feed derivado:
  - Colaborador: solicitudes propias recientes, colillas disponibles
  - Director: solicitudes Pending de su depto
- DTO: `{ Id, Title, Message, CreatedAt, Link }`
- IDs estables: `leave:{uuid}:pending`, `payslip:{uuid}:published`

Código en inglés, UI en español.
```

#### **Para generar PDF de colillas:**
```markdown
Necesito implementar la descarga de colillas como PDF.

Backend:
1. Agregar NuGet: `QuestPDF`
2. Crear endpoint `GET /api/payslips/{uuid}/pdf`:
   - Obtener datos de colilla desde BD (entidades existentes)
   - Generar PDF con QuestPDF
   - Incluir: salario base, extras, deducciones, bruto, neto, período, datos colaborador, fecha emisión
   - Retornar `File(pdfBytes, "application/pdf", "colilla_periodo_nombre.pdf")`

Frontend:
1. En página `MisColillas.razor`:
   - Botón "Descargar PDF"
   - Llamar `GET /api/payslips/{uuid}/pdf` con `ApiService`
   - Guardar/abrir en navegador usando JSInterop
   - Manejar errores con `ToastService`

Código en inglés, UI en español.
```

---

## ? Checklist de Implementación

### Fase 1: Configuración Base (Día 1) ?? 2-3 horas

- [ ] Crear proyecto Blazor WASM (.NET 10)
- [ ] Instalar dependencias NuGet
- [ ] Crear estructura de carpetas
- [ ] Migrar archivos críticos:
  - [ ] `Services/ApiService.cs`
  - [ ] `Services/AccessTokenService.cs`
  - [ ] `Services/ToastService.cs`
  - [ ] `Providers/CustomAuthStateProvider.cs`
  - [ ] `Providers/CookieDelegatingHandler.cs`
- [ ] Configurar `Program.cs` con políticas de roles
- [ ] Actualizar `_Imports.razor`
- [ ] Adaptar `App.razor` con `CascadingAuthenticationState`
- [ ] Configurar `appsettings.json` con URL del backend
- [ ] Verificar que compila sin errores

---

### Fase 2: Componentes UI Core (Día 1-2) ?? 3-4 horas

- [ ] Migrar `Components/DataTable.razor`
- [ ] Migrar `Components/Pagination.razor`
- [ ] Migrar `Components/ToastContainer.razor`
- [ ] Migrar `Components/CustomSelect/`
- [ ] Migrar `Components/Icon/`
- [ ] Migrar `Modals/ConfirmDeleteModal.razor`
- [ ] Probar cada componente individualmente

---

### Fase 3: Layouts y Navegación (Día 2) ?? 2-3 horas

- [ ] Migrar y adaptar `Layout/MainLayout.razor`
  - [ ] Agregar logo de Kai Construcciones
  - [ ] Aplicar paleta corporativa
  - [ ] Botón de logout
- [ ] Reescribir `Layout/NavMenu.razor` para roles TFG:
  - [ ] Menú de Colaborador
  - [ ] Menú de Director
  - [ ] Menú de RRHH/Admin
- [ ] Migrar `wwwroot/css/app.css` y adaptar colores
- [ ] Crear página `Login.razor`
- [ ] Crear página `Dashboard.razor` base

---

### Fase 4: Autenticación Real (Día 2-3) ?? 3-4 horas

- [ ] Configurar `RoleConstants.cs` con UUIDs reales de BD
- [ ] Actualizar `RolesHelper.cs` para 4 roles
- [ ] Implementar flujo de login completo
- [ ] Verificar refresh token automático
- [ ] Probar redirección a login en token expirado
- [ ] Probar autorización por rol en páginas
- [ ] Verificar claims en `CustomAuthStateProvider`

---

### Fase 5: Modo Demo (Día 3) ?? 3-4 horas

- [ ] Crear `Services/DemoModeService.cs`
- [ ] Modificar `CustomAuthStateProvider.cs` para demo mode
- [ ] Agregar UI de demo en topbar:
  - [ ] Switch ON/OFF
  - [ ] Dropdown de roles
  - [ ] Dropdown de departamento (si Director)
  - [ ] Botón "Aplicar"
- [ ] Probar cambio de rol en vivo
- [ ] Verificar que menú cambia según rol demo

---

### Fase 6: Páginas de Colaborador (Día 3-4) ?? 4-6 horas

- [ ] Crear página `MisSolicitudes.razor`
  - [ ] Integrar con `GET /api/requests/my`
  - [ ] Filtros por tipo, estado, fechas
  - [ ] Usar `DataTable` y `Pagination`
- [ ] Crear páginas de nueva solicitud:
  - [ ] `NuevaVacacion.razor`
  - [ ] `NuevoPermiso.razor`
  - [ ] `NuevaIncapacidad.razor`
  - [ ] `NuevaHoraExtra.razor`
- [ ] Implementar validación de cutoff 24h
- [ ] Crear página `MisColillas.razor`
  - [ ] Listar colillas por quincena
  - [ ] Botón "Descargar PDF"
- [ ] Crear página `Asistencia.razor` (básica)

---

### Fase 7: Páginas de Director (Día 4-5) ?? 3-4 horas

- [ ] Crear página `Aprobaciones.razor`
  - [ ] Tabs: Pendientes / Historial
  - [ ] Filtrar solo solicitudes del depto del director
  - [ ] Botones Aprobar / Rechazar
  - [ ] Modal de comentario para rechazo
  - [ ] Integrar con `POST /api/approvals/{uuid}/approve|reject`
- [ ] Crear `Dashboard.razor` para director
  - [ ] Estadísticas de su equipo

---

### Fase 8: Páginas de RRHH/Admin (Día 5-6) ?? 4-6 horas

- [ ] Crear página `Nomina.razor`
- [ ] Crear página `Aguinaldo.razor`
- [ ] Crear página `Liquidacion.razor`
- [ ] Crear página `Mantenimientos.razor`
- [ ] Crear página `Reportes.razor`
- [ ] Crear página `Seguridad.razor`
- [ ] Conectar con endpoints del backend

---

### Fase 9: Notificaciones (Día 6) ?? 3-4 horas

- [ ] Backend: Crear endpoint `GET /api/notifications/feed`
  - [ ] Derivar desde solicitudes/colillas
  - [ ] DTOs con IDs estables
- [ ] Frontend: Crear `Services/NotificationsService.cs`
- [ ] Agregar campana en `MainLayout.razor`
  - [ ] Badge con unread count
  - [ ] Dropdown con top 5
- [ ] Crear página `Notificaciones.razor`
- [ ] Implementar localStorage para estado leído

---

### Fase 10: PDFs de Colillas (Día 7) ?? 3-4 horas

- [ ] Backend: Agregar NuGet `QuestPDF`
- [ ] Backend: Crear endpoint `GET /api/payslips/{uuid}/pdf`
  - [ ] Generar PDF con desglose completo
  - [ ] Retornar como archivo descargable
- [ ] Frontend: Implementar descarga en `MisColillas.razor`
  - [ ] Llamar endpoint con `ApiService`
  - [ ] Manejar errores

---

### Fase 11: SignalR (Día 7-8) ?? 2-3 horas

- [ ] Backend: Crear `NotificationsHub.cs`
- [ ] Backend: Configurar `MapHub` en `Program.cs`
- [ ] Frontend: Migrar `Services/SignalRService.cs`
- [ ] Conectar en `MainLayout.razor`
- [ ] Probar notificaciones en tiempo real

---

### Fase 12: Validación y Refinamiento (Día 8-9) ?? 4-6 horas

- [ ] Probar todos los flujos por rol
- [ ] Verificar responsividad mobile
- [ ] Revisar accesibilidad (ARIA labels)
- [ ] Optimizar performance (lazy loading)
- [ ] Verificar manejo de errores
- [ ] Revisar textos en español
- [ ] Ajustar estilos finales
- [ ] Probar en diferentes navegadores

---

### Fase 13: Testing Final (Día 9-10) ?? 3-4 horas

- [ ] Probar modo demo con todos los roles
- [ ] Verificar cutoff de 24h funciona
- [ ] Probar aprobaciones (Director solo ve su depto)
- [ ] Verificar descarga de PDFs
- [ ] Probar notificaciones (feed + localStorage)
- [ ] Verificar refresh automático de tokens
- [ ] Confirmar: **NO DB SCHEMA CHANGES**
- [ ] Documentar rutas frontend por rol
- [ ] Documentar endpoints nuevos del backend

---

## ?? Resumen de Estimación

| Fase | Duración | Complejidad |
|------|----------|-------------|
| 1. Configuración Base | 2-3h | Baja |
| 2. Componentes UI | 3-4h | Media |
| 3. Layouts | 2-3h | Baja |
| 4. Autenticación | 3-4h | Media |
| 5. Modo Demo | 3-4h | Media |
| 6. Páginas Colaborador | 4-6h | Alta |
| 7. Páginas Director | 3-4h | Media |
| 8. Páginas RRHH/Admin | 4-6h | Alta |
| 9. Notificaciones | 3-4h | Media |
| 10. PDFs | 3-4h | Media |
| 11. SignalR | 2-3h | Baja |
| 12. Refinamiento | 4-6h | Media |
| 13. Testing | 3-4h | Baja |
| **TOTAL** | **40-55h** | **5-7 días laborales** |

---

## ?? Decisiones Clave

### ¿Qué NO migrar?

- ? Páginas específicas del dominio de transportistas (Vehicles, Drivers, Providers)
- ? Lógica de negocio específica (blacklists, dropoffs, perfiles de proveedor)
- ? Validaciones específicas del dominio anterior
- ? Helpers no aplicables (PlateSingleton, ValidateIsOnBlacklist)

### ¿Qué adaptar?

- ?? **NavMenu.razor**: Reescribir completamente para roles TFG
- ?? **MainLayout.razor**: Cambiar logo y colores
- ?? **RoleConstants.cs**: Cambiar UUIDs y nombres de roles
- ?? **RolesHelper.cs**: Adaptar para 4 roles
- ?? **app.css**: Actualizar paleta corporativa

### ¿Qué crear desde cero?

- ?? Todas las páginas de dominio específico (solicitudes, colillas, nómina)
- ?? `DemoModeService.cs`
- ?? `NotificationsService.cs`
- ?? `PayrollPeriodHelper.cs`
- ?? `CutoffValidator.cs`
- ?? Modales específicos del dominio

---

## ?? Errores Comunes a Evitar

### 1. **No inicializar CascadingAuthenticationState**
? Error:
```
Authorization requires a cascading parameter of type Task<AuthenticationState>
```

? Solución en `App.razor`:
```razor
<CascadingAuthenticationState>
    <Router>
        <Found>
            <AuthorizeRouteView RouteData="@routeData" DefaultLayout="@typeof(MainLayout)">
                <NotAuthorized>
                    <RedirectToLogin />
                </NotAuthorized>
            </AuthorizeRouteView>
        </Found>
    </Router>
</CascadingAuthenticationState>
```

---

### 2. **UUIDs de roles incorrectos**
? Error: Usar UUIDs de ejemplo o del proyecto anterior

? Solución: Copiar exactamente desde tu BD:
```sql
SELECT RoleUuid, RoleName FROM Roles;
```

---

### 3. **Olvidar agregar políticas en Program.cs**
? Error: Usar `[Authorize(Policy = "IsEmployee")]` sin definir la política

? Solución:
```csharp
builder.Services.AddAuthorizationCore(options =>
{
    options.AddPolicy("IsEmployee", policy =>
        policy.RequireRole(RoleConstants.Colaborador));
});
```

---

### 4. **No registrar servicios en DI**
? Error: Inyectar servicio no registrado

? Solución en `Program.cs`:
```csharp
builder.Services.AddScoped<ApiService>();
builder.Services.AddSingleton<IToastService, ToastService>();
builder.Services.AddScoped<DemoModeService>();
```

---

### 5. **No incluir Authorization en _Imports.razor**
? Error: `AuthorizeView` no reconocido

? Solución en `_Imports.razor`:
```razor
@using Microsoft.AspNetCore.Components.Authorization
@using Microsoft.AspNetCore.Authorization
```

---

### 6. **Conflictos de CORS en desarrollo**
? Error: `CORS policy blocked`

? Solución en backend `Program.cs`:
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("https://localhost:5001")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

app.UseCors("AllowFrontend");
```

---

### 7. **Refresh token no funciona por cookies**
? Error: Token no se envía en peticiones

? Solución: Usar `CookieDelegatingHandler`:
```csharp
builder.Services.AddTransient<CookieDelegatingHandler>();

builder.Services.AddScoped<HttpClient>(sp =>
{
    var handler = sp.GetRequiredService<CookieDelegatingHandler>();
    handler.InnerHandler = new HttpClientHandler();
    return new HttpClient(handler) { BaseAddress = new Uri(apiUrl) };
});
```

---

## ?? Referencias y Recursos

### Documentación Oficial
- [Blazor WebAssembly](https://learn.microsoft.com/en-us/aspnet/core/blazor/webassembly)
- [ASP.NET Core Authorization](https://learn.microsoft.com/en-us/aspnet/core/security/authorization)
- [SignalR with Blazor](https://learn.microsoft.com/en-us/aspnet/core/blazor/tutorials/signalr)

### Bibliotecas Clave
- [Blazored.SessionStorage](https://github.com/Blazored/SessionStorage)
- [QuestPDF](https://www.questpdf.com/)
- [ClosedXML](https://github.com/ClosedXML/ClosedXML)

---

## ?? Conclusión

Esta guía proporciona un roadmap completo para replicar la arquitectura del proyecto **FrontendIntacoTransportistas** en tu nuevo sistema de gestión de planilla (**FrontendTFG**).

**Ventajas de esta arquitectura**:
? Componentes reutilizables probados en producción
? Sistema de autenticación robusto con refresh automático
? Manejo de errores centralizado
? UI consistente con Bootstrap
? Fácil mantenimiento y escalabilidad
? Separación clara de responsabilidades

**Siguientes pasos**:
1. Clonar este documento en tu repositorio como `ARQUITECTURA.md`
2. Comenzar con la Fase 1 del checklist
3. Usar los prompts de Copilot para cada tarea
4. Marcar cada checkbox al completar
5. Documentar decisiones importantes

**¿Dudas?**
Usa los prompts específicos para que Copilot te ayude en cada fase.

---

**Última actualización**: Generado desde FrontendIntacoTransportistas (NET 10, Blazor WASM)
**Autor**: Guía de migración arquitectónica
**Versión**: 1.0
