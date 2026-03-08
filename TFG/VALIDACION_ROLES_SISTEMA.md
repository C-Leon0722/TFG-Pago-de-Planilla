# Validación de Roles del Sistema

## Roles Autorizados y Únicos

El sistema **SOLO** permite estos 4 roles, con UUIDs fijos:

| UUID | Nombre | Level | Descripción |
|------|--------|-------|-------------|
| `019B6CCB-71F7-7CD3-9FF7-8A77B68682E7` | **Admin** | 0 | Administrador del sistema (máximo privilegio) |
| `019B6CD2-D134-765F-BE73-0102B05D4686` | **RRHH** | 1 | Recursos Humanos |
| `019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD` | **Director** | 2 | Director de Departamento |
| `019B6CD4-8D9B-7909-8343-E435B624624C` | **Employee** | 3 | Colaborador/Empleado |

---

## ✅ Archivos Actualizados

### Backend

#### `Aplicacion/UseCases/RoleUseCase.cs`
- ✅ Agregado método `CreateIfNotExists(Guid uuid, string name, int level)` para permitir UUIDs fijos

#### `Aplicacion/UseCases/Pruebas/SystemSeedUseCase.cs`
- ✅ **Líneas 59-65**: Actualizado `SeedRoles()` con:
  - UUIDs fijos
  - Nombres correctos (Employee en lugar de Colaborador)
  - Niveles correctos (Admin=0, RRHH=1, Director=2, Employee=3)

#### `Aplicacion/UseCases/Pruebas/DemoDataSeedUseCase.cs`
- ✅ **Línea 139**: Cambiado búsqueda de `"Colaborador"` a `"Employee"`

### Frontend

#### `FrontendTFG/Utils/RoleConstants.cs`
- ✅ Nombres actualizados a los oficiales
- ✅ UUIDs corregidos en `RoleConstants.Uuids`
- ✅ `Colaborador` apunta a `"Employee"` para compatibilidad con UI

#### `FrontendTFG/Providers/CustomAuthStateProvider.cs`
- ✅ **Línea 35**: Usa `RoleName` en lugar de `RoleUuid` para claims
- ✅ **Líneas 163-172**: `MapRoleNameToUuid()` actualizado con UUIDs correctos

#### `FrontendTFG/Utils/RolesHelper.cs`
- ✅ Cambiado a usar **nombres de roles** en lugar de UUIDs
- ✅ `IsColaborador()` valida contra `"Employee"`

---

## 🔒 Garantías del Sistema

### 1. Seed de Roles
```csharp
// SystemSeedUseCase.cs - SeedRoles()
await _role.CreateIfNotExists(Guid.Parse("019B6CCB-71F7-7CD3-9FF7-8A77B68682E7"), "Admin", 0);
await _role.CreateIfNotExists(Guid.Parse("019B6CD2-D134-765F-BE73-0102B05D4686"), "RRHH", 1);
await _role.CreateIfNotExists(Guid.Parse("019B6CCB-2AE4-79FE-AFBF-7EDD58A906CD"), "Director", 2);
await _role.CreateIfNotExists(Guid.Parse("019B6CD4-8D9B-7909-8343-E435B624624C"), "Employee", 3);
```

- ✅ UUIDs fijos y predecibles
- ✅ Solo se crean si no existen
- ✅ No se permiten duplicados por UUID o Name

### 2. JWT Claims
```csharp
// JwtService.cs
new("role", account.RoleUu!.Name),  // "Admin", "RRHH", "Director", "Employee"
```

- ✅ El claim `role` contiene el **nombre del rol** (no el UUID)
- ✅ Compatible con `User.IsInRole()` de ASP.NET Core

### 3. Frontend Authorization
```csharp
// RoleConstants.cs
public const string Admin = "Admin";       // Para autorización
public const string RRHH = "RRHH";         // Para autorización
public const string Director = "Director"; // Para autorización  
public const string Colaborador = "Employee"; // Alias para UI, valor real "Employee"
```

- ✅ Las páginas Razor usan `RoleConstants.Colaborador` pero el valor es `"Employee"`
- ✅ Coincide con los nombres en la base de datos

### 4. Validación en Backend
```csharp
// ReportEndpoints.cs
private static bool CanAccessReports(ClaimsPrincipal principal)
    => principal.IsInRole("Admin") || 
       principal.IsInRole("RRHH") || 
       principal.IsInRole("Director");
```

- ✅ Usa **nombres** de roles
- ✅ Compatible con los claims del JWT

---

## 📝 Nomenclatura Unificada

| En Base de Datos | En RoleConstants (UI) | En Autorización Backend | Nivel |
|-----------------|----------------------|------------------------|-------|
| `Admin` | `RoleConstants.Admin` | `"Admin"` | 0 |
| `RRHH` | `RoleConstants.RRHH` | `"RRHH"` | 1 |
| `Director` | `RoleConstants.Director` | `"Director"` | 2 |
| `Employee` | `RoleConstants.Colaborador` | `"Employee"` | 3 |

> **Nota**: En el frontend se usa `RoleConstants.Colaborador` por legibilidad en español, pero el valor real es `"Employee"` para coincidir con la base de datos.

---

## 🧪 Pruebas Recomendadas

1. **Eliminar roles existentes** (si los hay mal configurados):
   ```sql
   DELETE FROM [Role] WHERE Name NOT IN ('Admin', 'RRHH', 'Director', 'Employee');
   ```

2. **Ejecutar el seed del sistema**:
   - Endpoint: `POST /api/dev-seed/system`
   - Verificar que solo se creen los 4 roles especificados

3. **Ejecutar el seed de demo**:
   - Endpoint: `POST /api/dev-seed/demo`
   - Verificar que los usuarios demo usen estos roles

4. **Validar JWT después de login**:
   - Decodificar el token en [jwt.io](https://jwt.io)
   - Verificar que el claim `role` contenga: `"Admin"`, `"RRHH"`, `"Director"`, o `"Employee"`

5. **Probar autorización**:
   - Cada rol debe poder acceder a sus páginas correspondientes
   - No debe haber más errores 401 por discrepancia de roles

---

## 🚨 Reglas Importantes

1. **NO se permiten más roles** - El sistema solo reconoce estos 4
2. **NO modificar UUIDs** - Son fijos y se usan como referencia en todo el sistema
3. **NO modificar nombres** - Deben ser exactamente: `Admin`, `RRHH`, `Director`, `Employee`
4. **NO modificar niveles** - Admin=0, RRHH=1, Director=2, Employee=3

---

## ✅ Checklist de Validación

- [x] UUIDs coinciden con los especificados
- [x] Nombres de roles son exactos (Admin, RRHH, Director, Employee)
- [x] Niveles correctos (0, 1, 2, 3)
- [x] SystemSeed solo crea estos 4 roles
- [x] DemoDataSeed usa estos roles (no crea nuevos)
- [x] RoleConstants unificado entre Frontend y Backend
- [x] JWT usa nombres de roles en claims
- [x] Autorización basada en nombres (no UUIDs)
