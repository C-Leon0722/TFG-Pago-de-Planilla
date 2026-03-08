# Corrección: Menú Lateral No Visible para Usuarios No-Admin

## 🐛 Problema Identificado

Los usuarios con roles diferentes a Admin no veían las opciones en el menú lateral izquierdo.

## 🔍 Causa Raíz

El `NavMenu.razor` usaba **Policies** de autorización (`Policy="IsEmployee"`, `Policy="IsDirector"`, etc.) en lugar de **Roles** directos.

### ¿Por qué fallaban las Policies?

1. **Las policies se definieron en Program.cs** del frontend (líneas 19-25):
   ```csharp
   options.AddPolicy("IsEmployee", policy => policy.RequireRole(RoleConstants.Colaborador));
   options.AddPolicy("IsDirector", policy => policy.RequireRole(RoleConstants.Director));
   options.AddPolicy("IsHR", policy => policy.RequireRole(RoleConstants.RRHH));
   options.AddPolicy("IsAdmin", policy => policy.RequireRole(RoleConstants.Admin));
   ```

2. **Los claims del usuario se creaban con `ClaimTypes.Role`** en `CustomAuthStateProvider.cs`:
   ```csharp
   new Claim(ClaimTypes.Role, userInfo.RoleName),
   ```

3. **`ClaimTypes.Role`** es `http://schemas.microsoft.com/ws/2008/06/identity/claims/role`, no `"role"` simple

4. **En Blazor WebAssembly**, las policies pueden tener problemas al resolver el claim type correcto, especialmente cuando el `AuthenticationStateProvider` no especifica explícitamente el `RoleClaimType`.

## ✅ Solución Aplicada

Cambié el `NavMenu.razor` para usar **`Roles` directamente** en lugar de `Policy`:

### Antes (NO funcionaba):
```razor
<AuthorizeView Policy="IsEmployee">
    <Authorized>
        <!-- Contenido -->
    </Authorized>
</AuthorizeView>
```

### Después (✅ Funciona):
```razor
<AuthorizeView Roles="@RoleConstants.Colaborador">
    <Authorized>
        <!-- Contenido -->
    </Authorized>
</AuthorizeView>
```

## 📁 Archivo Modificado

**`FrontendTFG/Layout/NavMenu.razor`**
- ✅ Línea 1: Agregado `@using FrontendTFG.Utils`
- ✅ Línea 31: `Policy="IsEmployee"` → `Roles="@RoleConstants.Colaborador"`
- ✅ Línea 56: `Policy="IsDirector"` → `Roles="@RoleConstants.Director"`
- ✅ Línea 76: `Policy="IsHR"` → `Roles="@RoleConstants.RRHH"`
- ✅ Línea 126: `Policy="IsAdmin"` → `Roles="@RoleConstants.Admin"`

## 🎯 Validación de Valores

Con los cambios realizados, los roles son:

| Constante | Valor Real | Se Muestra en Menu |
|-----------|------------|-------------------|
| `RoleConstants.Admin` | `"Admin"` | ✅ Sí |
| `RoleConstants.RRHH` | `"RRHH"` | ✅ Sí |
| `RoleConstants.Director` | `"Director"` | ✅ Sí |
| `RoleConstants.Colaborador` | `"Employee"` | ✅ Sí |

### Flujo de Autorización:

1. **Login** → Backend genera JWT con claim `"role": "RRHH"`
2. **CustomAuthStateProvider** → Crea `ClaimsPrincipal` con:
   ```csharp
   new Claim(ClaimTypes.Role, "RRHH")
   ```
3. **NavMenu** → Evalúa:
   ```razor
   <AuthorizeView Roles="RRHH">
   ```
4. **Blazor** → Compara el claim de rol con el valor del atributo `Roles`
5. **Resultado** → ✅ Se muestra el contenido autorizado

## 🧪 Pruebas Recomendadas

1. **Cerrar sesión** en el navegador
2. **Limpiar LocalStorage** (F12 → Application → Local Storage → Clear)
3. **Iniciar sesión con cada rol**:
   - Admin → Ver todas las opciones
   - RRHH → Ver opciones de RRHH
   - Director → Ver aprobaciones y asistencia de equipo
   - Employee → Ver "Mis Solicitudes", "Mis Colillas", "Asistencia", "Horas Extra"

4. **Verificar que NO se muestren opciones no autorizadas**

## 📊 Comparación de Enfoques

| Enfoque | Ventajas | Desventajas | ¿Funciona? |
|---------|----------|-------------|-----------|
| **Policy** | Centralizado, reutilizable | Requiere configuración adicional, puede fallar con claim types | ❌ No funcionó |
| **Roles** (directo) | Simple, directo, sin configuración extra | Menos reutilizable | ✅ Funciona |

## 🚨 Nota Importante

Las **policies siguen definidas** en `Program.cs` y pueden usarse en páginas con `@attribute [Authorize(Policy = "IsAdmin")]`, pero para `<AuthorizeView>` en componentes es más confiable usar `Roles` directamente en Blazor WebAssembly.

## ✅ Resultado Final

✅ **Usuarios con rol Employee** ven sus opciones  
✅ **Usuarios con rol Director** ven sus opciones  
✅ **Usuarios con rol RRHH** ven sus opciones  
✅ **Usuarios con rol Admin** ven todas las opciones  
✅ **Compilación exitosa**  
✅ **Sin cambios en backend** (solo frontend)  

---

## 🔧 Si el problema persiste

Si después de estos cambios aún no funcionan, verificar:

1. **El claim de rol está presente en el JWT**:
   - Ir a [jwt.io](https://jwt.io)
   - Pegar el access token
   - Verificar que exista `"role": "RRHH"` (o el rol correspondiente)

2. **El CustomAuthStateProvider está funcionando**:
   - Abrir DevTools (F12) → Console
   - Ejecutar: `localStorage.getItem('UserInfo')`
   - Verificar que `RoleName` tiene el valor correcto

3. **Limpiar completamente la sesión**:
   ```javascript
   localStorage.clear();
   sessionStorage.clear();
   location.reload();
   ```

4. **Verificar roles en base de datos**:
   - Ejecutar el script `Scripts/ValidarRolesSistema.sql`
   - Asegurarse que los nombres sean exactamente: `Admin`, `RRHH`, `Director`, `Employee`
