# ?? CHECKLIST DE ARCHIVOS A MIGRAR

## Leyenda
- ? = CRÍTICO - Migrar obligatoriamente
- ?? = RECOMENDADO - Migrar si usas la funcionalidad
- ? = OPCIONAL - Evaluar necesidad
- ?? = REQUIERE ADAPTACIÓN - No copiar directamente
- ?? = CAMBIAR NAMESPACE - Buscar/Reemplazar `FrontendIntacoTransportistas` ? `FrontendTFG`

---

## ?? SERVICIOS CORE

### ? Servicios Críticos (MIGRAR TODOS)

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `Services/ApiService.cs` | `Services/ApiService.cs` | ?? | Cliente HTTP con retry y refresh automático |
| `Services/AccessTokenService.cs` | `Services/AccessTokenService.cs` | ?? | Gestión de tokens JWT |
| `Services/ToastService.cs` | `Services/ToastService.cs` | ?? | Sistema de notificaciones toast |
| `Interface/IAccessTokenService.cs` | `Interface/IAccessTokenService.cs` | ?? | Interfaz de tokens |
| `Providers/CustomAuthStateProvider.cs` | `Providers/CustomAuthStateProvider.cs` | ???? | Estado de autenticación (adaptar para demo mode) |
| `Providers/CookieDelegatingHandler.cs` | `Providers/CookieDelegatingHandler.cs` | ?? | Manejo de cookies httpOnly |

### ?? Servicios Recomendados

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `Services/SignalRService.cs` | `Services/SignalRService.cs` | ?? | Notificaciones en tiempo real (si lo usas) |
| `Services/ExcelService.cs` | `Services/ExcelService.cs` | ?? | Exportación a Excel (si lo necesitas) |

### ? Servicios Opcionales

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `Services/FileUploadService.cs` | `Services/FileUploadService.cs` | ?? | Subida de archivos (solo si lo usas) |

---

## ?? COMPONENTES UI

### ? Componentes Críticos (MIGRAR TODOS)

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `Components/DataTable.razor` | `Components/DataTable.razor` | ?? | Tabla genérica con paginación/búsqueda/virtualización |
| `Components/Pagination.razor` | `Components/Pagination.razor` | ?? | Componente de paginación |
| `Components/ToastContainer.razor` | `Components/ToastContainer.razor` | ?? | Contenedor de notificaciones toast |
| `Components/CustomSelect/CustomSelect.razor` | `Components/CustomSelect/CustomSelect.razor` | ?? | Dropdown personalizado genérico |
| `Components/CustomSelect/CustomSelectModel.cs` | `Components/CustomSelect/CustomSelectModel.cs` | ?? | Modelo de opciones para dropdown |

### ?? Componentes Recomendados

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `Components/Icon/Icon.razor` | `Components/Icon/Icon.razor` | ?? | Sistema de iconos SVG |
| `Components/Icon/IconNames.cs` | `Components/Icon/IconNames.cs` | ???? | Catálogo de iconos (agregar nuevos para TFG) |
| `Components/PageHeader.razor` | `Components/PageHeader.razor` | ?? | Encabezado de página consistente |
| `Components/StatusSwitch.razor` | `Components/StatusSwitch.razor` | ?? | Switch para activar/desactivar estados |
| `Components/CustomSelect/CustomMultiSelect.razor` | `Components/CustomSelect/CustomMultiSelect.razor` | ?? | Multi-select (si lo necesitas) |

---

## ?? MODALES

### ?? Modales Recomendados

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `Modals/ConfirmDeleteModal.razor` | `Modals/ConfirmDeleteModal.razor` | ?? | Modal de confirmación de eliminación |
| `Modals/RedirectToLogin.razor` | `Modals/RedirectToLogin.razor` | ?? | Redirección a login |

### ? Modales Específicos (NO MIGRAR)

Los modales específicos del dominio de transportistas NO deben migrarse:
- ? `CreateProviderModal.razor`
- ? `CreateLocationModal.razor`
- ? `CreateCompanyModal.razor`
- ? `CreateUserModal.razor` (crear uno nuevo para TFG)
- ? `CreateBlacklistModal.razor`
- ? `CameraModal.razor`
- ? etc.

---

## ??? LAYOUTS

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `Layout/MainLayout.razor` | `Layout/MainLayout.razor` | ???? | Layout principal (cambiar logo, colores, agregar demo mode UI) |
| `Layout/NavMenu.razor` | `Layout/NavMenu.razor` | ???? | Menú de navegación (**REESCRIBIR COMPLETO** para roles TFG) |

---

## ??? UTILIDADES

### ? Utilidades Críticas

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `Utils/RoleConstants.cs` | `Utils/RoleConstants.cs` | ???? | **CAMBIAR UUIDs** a los de tu BD |
| `Utils/RolesHelper.cs` | `Utils/RolesHelper.cs` | ???? | Adaptar métodos para 4 roles (Admin, RRHH, Director, Colaborador) |
| `Utils/ModalNavigation.cs` | `Utils/ModalNavigation.cs` | ?? | Helper para mostrar/ocultar modales con JS |

### ?? Utilidades Recomendadas

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `Utils/StatusHelper.cs` | `Utils/StatusHelper.cs` | ?? | Si usas gestión de estados similar |
| `Utils/StringFormatter.cs` | `Utils/StringFormatter.cs` | ?? | Formateadores de strings |

### ? Utilidades Opcionales

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `Utils/CountryConstants.cs` | `Utils/CountryConstants.cs` | ?? | Constantes de países (solo si aplica) |
| `Utils/CountriesHelper.cs` | `Utils/CountriesHelper.cs` | ?? | Helpers de países (solo si aplica) |
| `Utils/FormStatusHelper.cs` | - | ? | Específico de formularios de transportistas |
| `Utils/ProfileEntryTypeOption.cs` | - | ? | Específico de perfiles |
| `Utils/ProfileTypeConstants.cs` | - | ? | Específico de perfiles |

### ? NO MIGRAR (Específicos del dominio de transportistas)

- ? `Utils/PlateSingleton.cs`
- ? `Utils/ValidateIsOnBlacklist.cs`

---

## ?? PÁGINAS

### ?? NO MIGRAR PÁGINAS ESPECÍFICAS

Las páginas del proyecto de transportistas son específicas del dominio y **NO deben migrarse**:

- ? `Pages/Dashboard.razor` (crear uno nuevo)
- ? `Pages/Users.razor` (si necesitas, crear uno adaptado)
- ? `Pages/Providers.razor`
- ? `Pages/Drivers.razor`
- ? `Pages/Vehicles.razor`
- ? `Pages/Locations.razor`
- ? `Pages/Cameras.razor`
- ? `Pages/BlacklistPage.razor`
- ? `Pages/Profiles.razor`
- ? `Pages/Requests.razor` (nombre igual pero funcionalidad diferente)
- ? `Pages/Records.razor`
- ? `Pages/FormBuilder.razor`
- ? `Pages/FormPage.razor`
- ? `Pages/Companies.razor`

### ? Páginas Genéricas (Adaptar)

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `Pages/Login.razor` | `Pages/Login.razor` | ???? | Adaptar DTOs y llamadas al backend |
| `Pages/ForgotPassword.razor` | `Pages/ForgotPassword.razor` | ???? | Si tu sistema lo tiene |
| `Pages/Index.razor` | `Pages/Index.razor` | ???? | Redirección inicial |
| `Pages/NotFound.razor` | `Pages/NotFound.razor` | ?? | Página 404 |

---

## ?? VALIDACIONES

### ? Modelos de Validación (NO MIGRAR)

Los modelos de validación son específicos del dominio anterior. **Crear nuevos** para TFG:

- ? `Validations/CreateUserValidationModel.cs` (crear uno nuevo si necesitas)
- ? `Validations/CreateProviderValidationModel.cs`
- ? `Validations/CreateCompanyValidationModel.cs`
- ? `Validations/CreateLocationValidationModel.cs`
- ? `Validations/CreateBlacklistValidationModel.cs`
- ? `Validations/UpsertCameraValidationModel.cs`
- ? `Validations/LoginValidationModel.cs` (crear uno nuevo)
- ? `Validations/ForgotPasswordValidationModel.cs` (crear uno nuevo si lo usas)
- ? `Validations/ChangeTemporaryPasswordValidationModel.cs`

**Crear nuevos para TFG**:
- ?? `Validations/CreateRequestValidationModel.cs`
- ?? `Validations/ApproveRequestValidationModel.cs`
- ?? etc.

---

## ?? ARCHIVOS RAÍZ

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `_Imports.razor` | `_Imports.razor` | ???? | Cambiar namespaces y agregar los nuevos |
| `App.razor` | `App.razor` | ???? | Verificar `CascadingAuthenticationState` |
| `Program.cs` | `Program.cs` | ???? | Adaptar políticas de roles y servicios |

---

## ?? ESTILOS

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `wwwroot/css/app.css` | `wwwroot/css/app.css` | ??? | **MIGRAR COMPLETO** + cambiar colores corporativos |
| `wwwroot/css/bootstrap/bootstrap.min.css` | `wwwroot/css/bootstrap/bootstrap.min.css` | ? | Bootstrap (copiar si es personalizado) |
| `wwwroot/css/dragula.css` | - | ? | Solo si usas drag & drop |

### Variables CSS a Cambiar en `app.css`

```css
/* ANTES (Intaco): */
--primary-color: #008E95;

/* DESPUÉS (Kai Construcciones): */
--primary-color: #0C226F;
--secondary-color: #5D6B9F;
--light-color: #B0BCDE;
--white-color: #FCFEFE;
```

---

## ??? IMÁGENES Y ASSETS

| Archivo | Acción | Notas |
|---------|--------|-------|
| `wwwroot/Images/logo_intaco.png` | ? NO | Logo de Intaco |
| `wwwroot/Images/logo_intaco_transparente.png` | ? NO | Logo de Intaco |
| `wwwroot/assets/logo.png` | ?? CREAR | Logo de Kai Construcciones |
| `wwwroot/Images/dotnet_bot.png` | ? | Placeholder, opcional |

---

## ?? CONFIGURACIÓN

| Archivo Origen | Destino | Acción | Notas |
|---------------|---------|--------|-------|
| `wwwroot/appsettings.json` | `wwwroot/appsettings.json` | ?? | **CAMBIAR** `ConnectionApi` a URL de tu backend |
| `FrontendIntacoTransportistas.csproj` | `FrontendTFG.csproj` | ?? | Copiar `<PackageReference>` necesarios |
| `Properties/launchSettings.json` | `Properties/launchSettings.json` | ?? | Adaptar puertos |

---

## ?? PROYECTO DE DTOs COMPARTIDO

Si tu backend ya tiene un proyecto de DTOs, NO necesitas migrar el proyecto `DatabaseDTOs`.

**En su lugar**:
1. Crea un proyecto compartido nuevo: `TFG.Shared`
2. Agrega referencias desde frontend y backend
3. Define tus DTOs allí:
   - `LoginDTO`, `LoginResponse`
   - `EmployeeDTO`, `RequestDTO`
   - `PayslipDTO`, etc.

---

## ?? SCRIPT DE MIGRACIÓN AUTOMÁTICA

### PowerShell Script para Copiar Archivos

```powershell
# Guardar como: migrate-files.ps1

$origen = "E:\Brete\INTACO-Registro-Transportistas\FrontendIntacoTransportistas"
$destino = "E:\Brete\TFG\FrontendTFG"

# Crear carpetas
New-Item -ItemType Directory -Force -Path "$destino\Components\CustomSelect"
New-Item -ItemType Directory -Force -Path "$destino\Components\Icon"
New-Item -ItemType Directory -Force -Path "$destino\Layout"
New-Item -ItemType Directory -Force -Path "$destino\Modals"
New-Item -ItemType Directory -Force -Path "$destino\Pages"
New-Item -ItemType Directory -Force -Path "$destino\Providers"
New-Item -ItemType Directory -Force -Path "$destino\Services"
New-Item -ItemType Directory -Force -Path "$destino\Interface"
New-Item -ItemType Directory -Force -Path "$destino\Utils"
New-Item -ItemType Directory -Force -Path "$destino\wwwroot\css"
New-Item -ItemType Directory -Force -Path "$destino\wwwroot\assets"

# Servicios Core
Copy-Item "$origen\Services\ApiService.cs" "$destino\Services\"
Copy-Item "$origen\Services\AccessTokenService.cs" "$destino\Services\"
Copy-Item "$origen\Services\ToastService.cs" "$destino\Services\"
Copy-Item "$origen\Interface\IAccessTokenService.cs" "$destino\Interface\"

# Providers
Copy-Item "$origen\Providers\CustomAuthStateProvider.cs" "$destino\Providers\"
Copy-Item "$origen\Providers\CookieDelegatingHandler.cs" "$destino\Providers\"

# Componentes
Copy-Item "$origen\Components\DataTable.razor" "$destino\Components\"
Copy-Item "$origen\Components\Pagination.razor" "$destino\Components\"
Copy-Item "$origen\Components\ToastContainer.razor" "$destino\Components\"
Copy-Item "$origen\Components\PageHeader.razor" "$destino\Components\"
Copy-Item "$origen\Components\StatusSwitch.razor" "$destino\Components\"
Copy-Item "$origen\Components\CustomSelect\*" "$destino\Components\CustomSelect\" -Recurse
Copy-Item "$origen\Components\Icon\*" "$destino\Components\Icon\" -Recurse

# Modales
Copy-Item "$origen\Modals\ConfirmDeleteModal.razor" "$destino\Modals\"

# Utils
Copy-Item "$origen\Utils\RoleConstants.cs" "$destino\Utils\"
Copy-Item "$origen\Utils\RolesHelper.cs" "$destino\Utils\"
Copy-Item "$origen\Utils\ModalNavigation.cs" "$destino\Utils\"

# Layouts
Copy-Item "$origen\Layout\MainLayout.razor" "$destino\Layout\"
Copy-Item "$origen\Layout\NavMenu.razor" "$destino\Layout\"

# Archivos raíz
Copy-Item "$origen\_Imports.razor" "$destino\"
Copy-Item "$origen\App.razor" "$destino\"
Copy-Item "$origen\Program.cs" "$destino\"

# Estilos
Copy-Item "$origen\wwwroot\css\app.css" "$destino\wwwroot\css\"
Copy-Item "$origen\wwwroot\appsettings.json" "$destino\wwwroot\"

Write-Host "? Archivos copiados exitosamente"
Write-Host "?? RECUERDA:"
Write-Host "   1. Cambiar namespaces de 'FrontendIntacoTransportistas' a 'FrontendTFG'"
Write-Host "   2. Actualizar UUIDs en RoleConstants.cs"
Write-Host "   3. Cambiar colores en app.css"
Write-Host "   4. Adaptar NavMenu.razor para roles TFG"
Write-Host "   5. Cambiar ConnectionApi en appsettings.json"
Write-Host "   6. Agregar logo en wwwroot/assets/logo.png"
```

**Para ejecutar**:
```powershell
# Editar rutas en el script
.\migrate-files.ps1
```

---

## ? CHECKLIST POST-MIGRACIÓN

Después de copiar archivos, verifica:

- [ ] Todos los archivos copiados tienen namespace `FrontendTFG`
- [ ] `RoleConstants.cs` tiene los UUIDs correctos de tu BD
- [ ] `RolesHelper.cs` tiene métodos para los 4 roles TFG
- [ ] `app.css` tiene la paleta corporativa de Kai Construcciones
- [ ] `NavMenu.razor` tiene los menús para Colaborador, Director, RRHH
- [ ] `MainLayout.razor` tiene el logo de Kai Construcciones
- [ ] `appsettings.json` tiene la URL correcta del backend
- [ ] `Program.cs` tiene las políticas de autorización TFG
- [ ] `_Imports.razor` tiene todos los namespaces TFG
- [ ] Proyecto compila sin errores

---

## ?? ARCHIVOS QUE DEFINITIVAMENTE NO MIGRAR

### Backend-Specific
- ? Todos los archivos de `TrasportistAPI/`
- ? Todos los archivos de `DatabaseDTOs/Models/` (entidades)
- ? Endpoints específicos del dominio

### Frontend Domain-Specific
- ? Páginas de vehículos, choferes, proveedores, cámaras
- ? Lógica de blacklists
- ? Lógica de perfiles de transportistas
- ? Form builder específico
- ? Validaciones de placas
- ? Helpers de dropoffs
- ? QueryExtensions (son del backend)

---

## ?? RESUMEN DE ARCHIVOS

| Categoría | Críticos (?) | Recomendados (??) | Opcionales (?) | Total |
|-----------|--------------|-------------------|----------------|-------|
| Servicios | 6 | 2 | 1 | 9 |
| Componentes UI | 5 | 5 | 0 | 10 |
| Modales | 0 | 2 | 0 | 2 |
| Layouts | 2 | 0 | 0 | 2 |
| Utilidades | 3 | 2 | 4 | 9 |
| Páginas | 4 | 0 | 0 | 4 |
| Estilos | 2 | 0 | 1 | 3 |
| Configuración | 3 | 0 | 0 | 3 |
| **TOTAL** | **25** | **11** | **6** | **42** |

---

## ?? Prioridad de Migración

### DÍA 1: Fundación (25 archivos críticos ?)
1. Servicios Core (6 archivos)
2. Componentes UI Core (5 archivos)
3. Layouts (2 archivos)
4. Utilidades (3 archivos)
5. Archivos raíz (3 archivos)
6. Estilos (2 archivos)
7. Configuración (3 archivos)
8. Páginas genéricas (4 archivos adaptados)

### DÍA 2: Mejoras (11 archivos recomendados ??)
1. Servicios adicionales (2 archivos)
2. Componentes UI adicionales (5 archivos)
3. Modales (2 archivos)
4. Utilidades opcionales (2 archivos)

### DÍA 3+: Desarrollo Nuevo
1. Crear páginas específicas de TFG
2. Crear servicios específicos (DemoModeService, NotificationsService, etc.)
3. Crear helpers específicos (PayrollPeriodHelper, CutoffValidator, etc.)
4. Crear validaciones nuevas

---

**Última actualización**: Documento generado para migración de FrontendIntacoTransportistas ? FrontendTFG
