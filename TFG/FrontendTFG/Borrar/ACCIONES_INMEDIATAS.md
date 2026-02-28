# ?? ACCIONES INMEDIATAS - Setup del Proyecto FrontendTFG

## ? Antes de empezar

**Lee primero**: `GUIA_MIGRACION_ARQUITECTURA_BLAZOR.md` para entender la arquitectura completa.

Este documento es una **lista de verificación rápida** de lo que DEBES hacer manualmente.

---

## ?? PASO 1: Crear el Proyecto Base

### 1.1 Crear proyecto Blazor WASM
```bash
cd "ruta/a/tu/workspace"
dotnet new blazorwasm -n FrontendTFG -f net10.0
cd FrontendTFG
```

### 1.2 Instalar paquetes NuGet
```bash
dotnet add package Blazored.SessionStorage --version 2.4.0
dotnet add package Microsoft.AspNetCore.Components.Authorization --version 10.0.2
dotnet add package Microsoft.AspNetCore.SignalR.Client --version 10.0.2
dotnet add package Microsoft.AspNetCore.WebUtilities --version 10.0.2
```

### 1.3 (Opcional) Para PDFs y Excel
```bash
dotnet add package QuestPDF --version 2024.12.3
dotnet add package ClosedXML --version 0.105.0
```

---

## ?? PASO 2: Crear Estructura de Carpetas

```bash
# Desde la raíz de FrontendTFG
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
mkdir wwwroot\css
mkdir wwwroot\Images
mkdir wwwroot\assets
```

---

## ?? PASO 3: Copiar Archivos del Proyecto Actual

### 3.1 Servicios Core (CRÍTICOS)
Copiar estos archivos desde `FrontendIntacoTransportistas/` a `FrontendTFG/`:

```
? Services/ApiService.cs                    ? Services/ApiService.cs
? Services/AccessTokenService.cs            ? Services/AccessTokenService.cs
? Services/ToastService.cs                  ? Services/ToastService.cs
? Interface/IAccessTokenService.cs          ? Interface/IAccessTokenService.cs
? Providers/CustomAuthStateProvider.cs      ? Providers/CustomAuthStateProvider.cs
? Providers/CookieDelegatingHandler.cs      ? Providers/CookieDelegatingHandler.cs
```

**Después de copiar**: Cambiar namespace de `FrontendIntacoTransportistas` a `FrontendTFG`

### 3.2 Componentes UI (CRÍTICOS)
```
? Components/DataTable.razor                ? Components/DataTable.razor
? Components/Pagination.razor               ? Components/Pagination.razor
? Components/ToastContainer.razor           ? Components/ToastContainer.razor
? Components/CustomSelect/CustomSelect.razor ? Components/CustomSelect/CustomSelect.razor
? Components/CustomSelect/CustomSelectModel.cs ? Components/CustomSelect/CustomSelectModel.cs
```

**Después de copiar**: Cambiar namespace de `FrontendIntacoTransportistas` a `FrontendTFG`

### 3.3 Componentes UI (RECOMENDADOS)
```
?? Components/Icon/Icon.razor                ? Components/Icon/Icon.razor
?? Components/Icon/IconNames.cs              ? Components/Icon/IconNames.cs
?? Components/PageHeader.razor               ? Components/PageHeader.razor
?? Components/StatusSwitch.razor             ? Components/StatusSwitch.razor
?? Modals/ConfirmDeleteModal.razor           ? Modals/ConfirmDeleteModal.razor
```

### 3.4 Utilidades
```
? Utils/RoleConstants.cs                    ? Utils/RoleConstants.cs (?? CAMBIAR UUIDs)
? Utils/RolesHelper.cs                      ? Utils/RolesHelper.cs (adaptar métodos)
? Utils/ModalNavigation.cs                  ? Utils/ModalNavigation.cs
```

### 3.5 Layouts
```
? Layout/MainLayout.razor                   ? Layout/MainLayout.razor (?? ADAPTAR)
? Layout/NavMenu.razor                      ? Layout/NavMenu.razor (?? REESCRIBIR)
```

### 3.6 Archivos Raíz
```
? _Imports.razor                            ? _Imports.razor (?? ADAPTAR)
? App.razor                                 ? App.razor (revisar)
? Program.cs                                ? Program.cs (?? ADAPTAR)
```

### 3.7 Estilos
```
? wwwroot/css/app.css                       ? wwwroot/css/app.css (?? CAMBIAR COLORES)
```

---

## ?? PASO 4: ADAPTACIONES CRÍTICAS

### 4.1 Cambiar Namespaces en TODOS los archivos copiados

**Buscar y reemplazar** en todo el proyecto:
```
FrontendIntacoTransportistas ? FrontendTFG
```

**Herramientas**:
- VS: Ctrl+Shift+H (Replace in Files)
- VS Code: Ctrl+Shift+F (Find in Files) ? Replace All

---

### 4.2 Actualizar `Utils/RoleConstants.cs`

**?? SÚPER IMPORTANTE**: Cambiar UUIDs por los de TU base de datos.

```csharp
namespace FrontendTFG.Utils;

public static class RoleConstants
{
    // ?? COPIAR ESTOS UUIDs EXACTAMENTE DESDE TU BD
    // Ejecuta: SELECT RoleUuid, RoleName FROM Roles;
    
    public const string RRHH = "019b6cd2-d134-765f-be73-0102b05d4686";
    public const string Director = "019b6ccb-2ae4-79fe-afbf-7edd58a906cd";
    public const string Admin = "019b6ccb-71f7-7cd3-9ff7-8a77b68682e7";
    public const string Colaborador = "019b6cd4-8d9b-7909-8343-e435b624624c";
}
```

---

### 4.3 Actualizar `Utils/RolesHelper.cs`

Cambiar los métodos para los 4 roles nuevos:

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

---

### 4.4 Actualizar `_Imports.razor`

```razor
@using System.Net.Http
@using System.Net.Http.Json
@using Microsoft.AspNetCore.Components.Forms
@using Microsoft.AspNetCore.Components.Routing
@using Microsoft.AspNetCore.Components.Web
@using Microsoft.AspNetCore.Components.Web.Virtualization
@using Microsoft.AspNetCore.Components.WebAssembly.Http
@using Microsoft.AspNetCore.Components.Authorization
@using Microsoft.AspNetCore.Authorization
@using Microsoft.JSInterop

@using FrontendTFG
@using FrontendTFG.Layout
@using FrontendTFG.Pages
@using FrontendTFG.Services
@using FrontendTFG.Providers
@using FrontendTFG.Modals
@using FrontendTFG.Validations
@using FrontendTFG.Utils
@using FrontendTFG.Components
@using FrontendTFG.Components.CustomSelect
@using FrontendTFG.Components.Icon
```

---

### 4.5 Actualizar `Program.cs`

```csharp
using Blazored.SessionStorage;
using FrontendTFG;
using FrontendTFG.Providers;
using FrontendTFG.Services;
using FrontendTFG.Utils;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// ?? CAMBIAR URL del backend
var connectionApi = builder.Configuration["ConnectionApi"] ?? "https://localhost:7000/";

// Registrar SessionStorage
builder.Services.AddBlazoredSessionStorage();

// Registrar servicios de autenticación
builder.Services.AddScoped<IAccessTokenService, AccessTokenService>();
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CustomAuthStateProvider>());

// ?? POLÍTICAS PARA ROLES TFG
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

// Registrar servicios de notificaciones
builder.Services.AddSingleton<IToastService, ToastService>();

// Registrar delegating handler
builder.Services.AddTransient<CookieDelegatingHandler>();

// Configurar HttpClient
builder.Services.AddScoped<HttpClient>(sp =>
{
    var cookieHandler = sp.GetRequiredService<CookieDelegatingHandler>();
    cookieHandler.InnerHandler = new HttpClientHandler();

    return new HttpClient(cookieHandler)
    {
        BaseAddress = new Uri(connectionApi)
    };
});

// Registrar servicios de negocio
builder.Services.AddScoped<ApiService>();

// Construir y ejecutar
await builder.Build().RunAsync();
```

---

### 4.6 Actualizar `App.razor`

```razor
@using Microsoft.AspNetCore.Components.Authorization
@inject IJSRuntime JSRuntime
@inject CustomAuthStateProvider _customAuthStateProvider
@inject ApiService _apiService

<CascadingAuthenticationState>
    @if (_isInitialized)
    {
        <Router AppAssembly="@typeof(Program).Assembly">
            <Found Context="routeData">
                @if (routeData.PageType == typeof(Pages.Login))
                {
                    <AuthorizeRouteView RouteData="@routeData" />
                }
                else
                {
                    <AuthorizeRouteView RouteData="@routeData" DefaultLayout="@typeof(MainLayout)" Context="routeViewAuthContext">
                        <NotAuthorized>
                            @if (!routeViewAuthContext.User.Identity!.IsAuthenticated)
                            {
                                <RedirectToLogin />
                            }
                            else
                            {
                                <p>No estás autorizado para ver esta página.</p>
                            }
                        </NotAuthorized>
                    </AuthorizeRouteView>
                }
            </Found>
            <NotFound>
                <LayoutView Layout="@typeof(MainLayout)">
                    <p>Lo sentimos, no encontramos la página que estás buscando.</p>
                </LayoutView>
            </NotFound>
        </Router>
        <ToastContainer />
    }
    else
    {
        <div style="display: flex; justify-content: center; align-items: center; height: 100vh;">
            <div class="spinner-border text-primary" role="status">
                <span class="visually-hidden">Cargando...</span>
            </div>
        </div>
    }
</CascadingAuthenticationState>

@code {
    private bool _isInitialized = false;

    protected override async Task OnInitializedAsync()
    {
        _isInitialized = true;
    }
}
```

---

### 4.7 Actualizar `wwwroot/appsettings.json`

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

?? **Cambiar el puerto** al de tu backend.

---

### 4.8 Actualizar `wwwroot/css/app.css`

**BUSCAR** estas líneas y **REEMPLAZAR** colores:

```css
/* DE: */
.btn-primary {
    background-color: #008E95;  /* Color Intaco */
}

/* A: */
.btn-primary {
    background-color: #0C226F;  /* Color Kai Construcciones */
}
```

**AGREGAR** al inicio del archivo:

```css
:root {
    --primary-color: #0C226F;
    --secondary-color: #5D6B9F;
    --light-color: #B0BCDE;
    --white-color: #FCFEFE;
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

### 4.9 Reescribir `Layout/NavMenu.razor`

**BORRAR TODO** el contenido del archivo copiado y crear uno nuevo para roles TFG:

```razor
@inject Services.ApiService _apiService
@inject CustomAuthStateProvider _customAuthStateProvider
@using Microsoft.AspNetCore.Components.Authorization

<div class="@NavMenuCssClass nav-scrollable h-100" @onclick="ToggleNavMenu">
    <nav class="nav flex-column">
        <div class="px-3 pb-4 pt-4">
            <AuthorizeView>
                <NotAuthorized>
                    <div class="container">
                        <div class="d-flex">
                            <Icon Name="@IconNames.User" Color="white" Width="50" Height="50" Class="me-2" />
                            <div class="d-flex justify-content-center flex-column">
                                <span class="text-white" style="font-size: 14px">Invitado</span>
                                <span class="text-white" style="font-size: 16px">Invitado</span>
                            </div>
                        </div>
                    </div>
                </NotAuthorized>
                <Authorized>
                    <div class="container">
                        <div class="d-flex">
                            <Icon Name="@IconNames.User" Color="white" Width="50" Height="50" Class="me-2" />
                            <div class="d-flex justify-content-center flex-column">
                                <span class="text-white" style="font-size: 14px">@_user?.RoleName</span>
                                <span class="text-white" style="font-size: 16px">@context.User.Identity?.Name</span>
                            </div>
                        </div>
                    </div>
                </Authorized>
            </AuthorizeView>
        </div>

        @* ===== MENÚ DE COLABORADOR ===== *@
        <AuthorizeView Policy="IsEmployee">
            <Authorized>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="dashboard">
                        <Icon Name="@IconNames.Dashboard" Width="26" Height="26" Class="me-2" />
                        Inicio
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="mis-solicitudes">
                        <Icon Name="@IconNames.FileText" Width="22" Height="22" Class="me-2" />
                        Mis Solicitudes
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="mis-colillas">
                        <Icon Name="@IconNames.Document" Width="22" Height="22" Class="me-2" />
                        Mis Colillas
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="asistencia">
                        <Icon Name="@IconNames.Calendar" Width="22" Height="22" Class="me-2" />
                        Asistencia
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="notificaciones">
                        <Icon Name="@IconNames.Bell" Width="24" Height="24" Class="me-2" />
                        Notificaciones
                    </NavLink>
                </div>
            </Authorized>
        </AuthorizeView>

        @* ===== MENÚ DE DIRECTOR ===== *@
        <AuthorizeView Policy="IsDirector">
            <Authorized>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="dashboard">
                        <Icon Name="@IconNames.Dashboard" Width="26" Height="26" Class="me-2" />
                        Dashboard
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="aprobaciones">
                        <Icon Name="@IconNames.CheckCircle" Width="22" Height="22" Class="me-2" />
                        Aprobaciones
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="notificaciones">
                        <Icon Name="@IconNames.Bell" Width="24" Height="24" Class="me-2" />
                        Notificaciones
                    </NavLink>
                </div>
            </Authorized>
        </AuthorizeView>

        @* ===== MENÚ DE RRHH/ADMIN ===== *@
        <AuthorizeView Policy="IsHR">
            <Authorized>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="dashboard">
                        <Icon Name="@IconNames.Dashboard" Width="26" Height="26" Class="me-2" />
                        Dashboard
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="nomina">
                        <Icon Name="@IconNames.DollarSign" Width="22" Height="22" Class="me-2" />
                        Nómina
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="aguinaldo">
                        <Icon Name="@IconNames.Gift" Width="22" Height="22" Class="me-2" />
                        Aguinaldo
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="liquidacion">
                        <Icon Name="@IconNames.FileText" Width="22" Height="22" Class="me-2" />
                        Liquidación
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="mantenimientos">
                        <Icon Name="@IconNames.Settings" Width="22" Height="22" Class="me-2" />
                        Mantenimientos
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="reportes">
                        <Icon Name="@IconNames.BarChart" Width="22" Height="22" Class="me-2" />
                        Reportes
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="seguridad">
                        <Icon Name="@IconNames.Shield" Width="22" Height="22" Class="me-2" />
                        Seguridad
                    </NavLink>
                </div>
                <div class="nav-item px-3">
                    <NavLink class="nav-link" href="notificaciones">
                        <Icon Name="@IconNames.Bell" Width="24" Height="24" Class="me-2" />
                        Notificaciones
                    </NavLink>
                </div>
            </Authorized>
        </AuthorizeView>
    </nav>
</div>

@code {
    private bool collapseNavMenu = true;
    private LoginResponse? _user;

    private string NavMenuCssClass => collapseNavMenu ? "collapse" : "";

    protected override async Task OnInitializedAsync()
    {
        _user = await _customAuthStateProvider.GetUserInfo();
    }

    private void ToggleNavMenu()
    {
        collapseNavMenu = !collapseNavMenu;
    }
}
```

---

### 4.10 Adaptar `Layout/MainLayout.razor`

**CAMBIAR** el logo y mantener la estructura:

```razor
@inherits LayoutComponentBase
@inject NavigationManager _navigationManager
@inject ApiService _apiService
@inject CustomAuthStateProvider _customAuthStateProvider

<nav class="navbar top-banner position-relative" style="opacity:0.999; background-color: #0C226F">
    <div class="container-fluid d-flex justify-content-between align-items-center">
        <div class="navbar-brand d-flex align-items-center m-0 p-0">
            @* ?? CAMBIAR logo *@
            <img src="/assets/logo.png" alt="Kai Construcciones" height="50" />
        </div>

        <button class="d-flex justify-content-center align-items-center text-white"
                style="all:unset; cursor: pointer"
                @onclick="HandleLogoutClick"
                disabled="@isLoading">
            @if (isLoading)
            {
                <span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>
                <span>Cerrando sesión...</span>
            }
            else
            {
                <Icon Name="@IconNames.Login" Width="26" Height="26" Color="white" Class="me-2" />
                <span>Cerrar sesión</span>
            }
        </button>
    </div>
</nav>

<div class="page">
    <div class="sidebar" style="border-radius: 0 0 2rem 0; background-color: #5D6B9F;">
        <NavMenu />
    </div>

    <main>
        @Body
    </main>
</div>

@code {
    private bool isLoading = false;

    protected override async Task OnInitializedAsync()
    {
        var user = await _customAuthStateProvider.GetUserInfo();
        if (user != null)
        {
            RolesHelper.Initialize(user.RoleUuid);
        }
    }

    private async Task HandleLogoutClick()
    {
        try
        {
            isLoading = true;
            StateHasChanged();

            var logout = await _apiService.Logout();
            RolesHelper.Clear();
            
            _navigationManager.NavigateTo("login");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error en logout: {ex.Message}");
        }
        finally
        {
            isLoading = false;
        }
    }
}
```

---

## ??? PASO 5: Agregar Logo

1. Colocar el logo de Kai Construcciones en:
   ```
   wwwroot/assets/logo.png
   ```

2. Si no tienes logo aún, crear un placeholder:
   ```
   wwwroot/assets/logo.png  (imagen placeholder)
   ```

---

## ?? PASO 6: Verificar que Compila

```bash
dotnet build
```

**Si hay errores**:
- Revisar que todos los namespaces digan `FrontendTFG`
- Verificar que las referencias a `IconNames` existan
- Verificar que `LoginResponse` esté importado (puede estar en un proyecto compartido)

---

## ?? PASO 7: Crear Páginas Básicas para Probar

### 7.1 Crear `Pages/Login.razor`

```razor
@page "/login"
@layout MinimalLayout
@inject ApiService _apiService
@inject CustomAuthStateProvider _authStateProvider
@inject NavigationManager _navigation
@inject IToastService _toast

<div class="container d-flex justify-content-center align-items-center" style="min-height: 100vh;">
    <div class="card" style="width: 400px;">
        <div class="card-body">
            <h3 class="text-center mb-4">Iniciar Sesión</h3>
            
            <EditForm Model="@loginModel" OnValidSubmit="HandleLogin">
                <DataAnnotationsValidator />
                
                <div class="mb-3">
                    <label class="form-label">Email</label>
                    <InputText @bind-Value="loginModel.Email" class="form-control" />
                    <ValidationMessage For="@(() => loginModel.Email)" />
                </div>

                <div class="mb-3">
                    <label class="form-label">Contraseña</label>
                    <InputText @bind-Value="loginModel.Password" type="password" class="form-control" />
                    <ValidationMessage For="@(() => loginModel.Password)" />
                </div>

                <button type="submit" class="btn btn-primary w-100" disabled="@isLoading">
                    @if (isLoading)
                    {
                        <span class="spinner-border spinner-border-sm me-2"></span>
                        <span>Iniciando sesión...</span>
                    }
                    else
                    {
                        <span>Iniciar Sesión</span>
                    }
                </button>
            </EditForm>
        </div>
    </div>
</div>

@code {
    private LoginModel loginModel = new();
    private bool isLoading = false;

    private async Task HandleLogin()
    {
        isLoading = true;
        
        try
        {
            // ?? Adaptar según tu LoginDTO
            var result = await _apiService.PostApiDataAsync<LoginResponse>("api/auth/login", loginModel);
            
            if (result.IsSuccess && result.Data != null)
            {
                await _authStateProvider.SetCurrentUser(
                    result.Data.UserUuid,
                    result.Data.UserName,
                    result.Data.UserEmail,
                    result.Data.RoleName,
                    result.Data.RoleUuid,
                    result.Data.AccessToken,
                    result.Data.AccessTokenExpiration,
                    false
                );

                _toast.Success("Sesión iniciada correctamente");
                _navigation.NavigateTo("/dashboard");
            }
            else
            {
                _toast.Error(result.ErrorMessage ?? "Error al iniciar sesión");
            }
        }
        catch (Exception ex)
        {
            _toast.Error($"Error: {ex.Message}");
        }
        finally
        {
            isLoading = false;
        }
    }

    public class LoginModel
    {
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
    }

    // ?? Necesitas este DTO - adaptarlo según tu backend
    public class LoginResponse
    {
        public Guid UserUuid { get; set; }
        public string UserName { get; set; } = "";
        public string UserEmail { get; set; } = "";
        public string RoleName { get; set; } = "";
        public Guid RoleUuid { get; set; }
        public string AccessToken { get; set; } = "";
        public DateTime AccessTokenExpiration { get; set; }
    }
}
```

### 7.2 Crear `Pages/Dashboard.razor`

```razor
@page "/dashboard"
@attribute [Authorize]

<div class="container py-4">
    <h1>Dashboard</h1>
    
    <AuthorizeView Policy="IsEmployee">
        <Authorized>
            <p>Vista de Colaborador</p>
        </Authorized>
    </AuthorizeView>

    <AuthorizeView Policy="IsDirector">
        <Authorized>
            <p>Vista de Director</p>
        </Authorized>
    </AuthorizeView>

    <AuthorizeView Policy="IsHR">
        <Authorized>
            <p>Vista de RRHH</p>
        </Authorized>
    </AuthorizeView>
</div>
```

### 7.3 Crear `Modals/RedirectToLogin.razor`

```razor
@inject NavigationManager _navigation

@code {
    protected override void OnInitialized()
    {
        _navigation.NavigateTo("/login", forceLoad: true);
    }
}
```

---

## ?? PASO 8: Ejecutar y Probar

```bash
dotnet run
```

**Deberías ver**:
- ? Página de login carga
- ? No hay error de `CascadingAuthenticationState`
- ? Estilos funcionan
- ? Componentes `Icon`, `ToastContainer` funcionan

---

## ?? PASO 9: Usar Copilot para el Resto

Ahora que tienes la base funcionando, usa los **prompts de Copilot** del documento `GUIA_MIGRACION_ARQUITECTURA_BLAZOR.md` sección "Instrucciones para Copilot" para crear:

1. Modo Demo
2. Páginas de Colaborador
3. Páginas de Director
4. Páginas de RRHH
5. Sistema de notificaciones
6. PDFs de colillas

---

## ?? Referencias Rápidas

- **Guía completa**: `GUIA_MIGRACION_ARQUITECTURA_BLAZOR.md`
- **Checklist detallado**: Ver sección "Checklist de Implementación" en la guía
- **Prompts para Copilot**: Ver sección "Instrucciones para Copilot" en la guía

---

## ? FAQ

**P: ¿Dónde obtengo los UUIDs de roles?**
R: Ejecuta en tu BD: `SELECT RoleUuid, RoleName FROM Roles;`

**P: ¿Qué hago si ApiService no compila?**
R: Verifica que tienes `ApiResult<T>` definido o crea uno simple con `IsSuccess`, `Data`, `ErrorMessage`, `StatusCode`.

**P: ¿Cómo sé si el backend está listo?**
R: Verifica que estos endpoints existen: `/api/auth/login`, `/api/auth/refresh`, `/api/auth/logout`

**P: ¿Necesito cambiar algo en el backend?**
R: Posiblemente sí. Revisa que acepte las peticiones del frontend (CORS, cookies, JWT).

---

## ? Checklist Final

Antes de pedir ayuda a Copilot, verifica:

- [ ] Proyecto compila sin errores
- [ ] Todos los namespaces dicen `FrontendTFG`
- [ ] UUIDs de roles están correctos
- [ ] Políticas de autorización definidas en `Program.cs`
- [ ] `appsettings.json` tiene la URL correcta del backend
- [ ] Logo en `wwwroot/assets/logo.png`
- [ ] Paleta de colores actualizada en `app.css`
- [ ] Página de login se ve bien
- [ ] `ToastContainer` funciona (probar con login fallido)

---

**?? Si todos los checks están OK, ¡estás listo para desarrollar con Copilot!**
