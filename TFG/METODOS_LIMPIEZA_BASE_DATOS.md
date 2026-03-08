# ✅ MÉTODOS DE LIMPIEZA DE BASE DE DATOS

## 🎯 Dos Opciones de Limpieza

### **1️⃣ Limpieza SELECTIVA** - `ResetDemoDataKeepingSystemSeedAsync()`

**Endpoint**: `DELETE /api/dev-seed/reset-demo`

#### **QUÉ ELIMINA** (Hard Delete):
- ✅ Todas las planillas y colillas generadas
- ✅ Todos los períodos de nómina y calendarios
- ✅ Todas las horas extra solicitadas
- ✅ Todos los permisos/vacaciones
- ✅ Todo el historial de asistencia
- ✅ Todas las deducciones de empleados
- ✅ Todos los contratos laborales
- ✅ Todos los aguinaldos pagados
- ✅ Todas las liquidaciones
- ✅ Todos los feriados
- ✅ **Todas las cuentas de usuario EXCEPTO admin@kaiconstrucciones.cr**
- ✅ **Todos los empleados EXCEPTO el admin**
- ✅ **Todas las personas EXCEPTO el admin**
- ✅ Todos los departamentos y puestos de trabajo
- ✅ **Tipos de deducciones DEMO** (ej: ASOC_SOL_5%, AHORRO_VOL_3%, PRESTAMO_FIJO)

#### **QUÉ CONSERVA**:
- ✅ **Roles del sistema** (Admin, RRHH, Director, Colaborador)
- ✅ **Tipos de permisos** (VAC, INC, PPAG, PNPAG, SUSP)
- ✅ **Horarios estándar** (Jornada Diurna, Mixta, Nocturna)
- ✅ **Tipos de deducciones estatutarias** (CCSS_SEM, CCSS_IVM, BANCO_POPULAR_EMP, etc.)
- ✅ **Tipos de ingresos** (BASE, OT, HOLIDAY, BONUS)
- ✅ **Empresa Kai Construcciones S.A**
- ✅ **Usuario admin@kaiconstrucciones.cr** y su cuenta

#### **Uso Recomendado**:
```bash
# Limpiar datos demo pero mantener configuración base
curl -X DELETE http://localhost:5000/api/dev-seed/reset-demo
```

**Después de ejecutar**:
```bash
# Volver a generar datos demo limpios
curl -X POST http://localhost:5000/api/dev-seed/demo
```

---

### **2️⃣ Limpieza TOTAL** - `NukeDatabaseHardDeleteEverything()`

**Endpoint**: `DELETE /api/dev-seed/nuke`

#### **⚠️ ADVERTENCIA**: Este método elimina **ABSOLUTAMENTE TODO**

#### **QUÉ ELIMINA** (Hard Delete):
- ❌ **TODOS** los datos de planillas, colillas, períodos
- ❌ **TODAS** las horas extra, permisos, asistencias
- ❌ **TODAS** las deducciones, contratos, aguinaldos
- ❌ **TODOS** los feriados
- ❌ **TODAS** las cuentas de usuario (incluyendo admin)
- ❌ **TODOS** los empleados y personas
- ❌ **TODOS** los departamentos y puestos
- ❌ **TODAS** las empresas
- ❌ **TODOS** los tipos de permisos
- ❌ **TODOS** los horarios de trabajo
- ❌ **TODOS** los tipos de deducciones e ingresos
- ❌ **TODOS** los roles del sistema

#### **QUÉ CONSERVA**:
- ✅ **NADA** - Base de datos completamente vacía

#### **Uso Recomendado**:
```bash
# ⚠️ Solo usar cuando quieras empezar COMPLETAMENTE desde cero
curl -X DELETE http://localhost:5000/api/dev-seed/nuke
```

**Después de ejecutar**:
```bash
# 1. Recrear datos del sistema
curl -X POST http://localhost:5000/api/dev-seed/system

# 2. Recrear empresa Kai y admin manualmente o ejecutar demo
curl -X POST http://localhost:5000/api/dev-seed/demo
```

---

## 📋 Comparación Rápida

| Característica | ResetDemo | Nuke |
|----------------|-----------|------|
| Elimina datos demo | ✅ | ✅ |
| Conserva Roles | ✅ | ❌ |
| Conserva Tipos de Permisos | ✅ | ❌ |
| Conserva Horarios | ✅ | ❌ |
| Conserva Deducciones Sistema | ✅ | ❌ |
| Conserva Tipos de Ingresos | ✅ | ❌ |
| Conserva Empresa Kai | ✅ | ❌ |
| Conserva Admin User | ✅ | ❌ |
| Elimina Deducciones Demo | ✅ | ✅ |
| Listo para seed demo | ✅ | ❌ |

---

## 🔄 Flujos de Trabajo Recomendados

### **Escenario 1: Limpiar y Regenerar Datos Demo**
```bash
# 1. Limpiar datos demo (conserva configuración)
DELETE /api/dev-seed/reset-demo

# 2. Generar nuevos datos demo
POST /api/dev-seed/demo
```

### **Escenario 2: Empezar Completamente desde Cero**
```bash
# 1. Eliminar TODO
DELETE /api/dev-seed/nuke

# 2. Recrear datos del sistema
POST /api/dev-seed/system

# 3. Generar datos demo
POST /api/dev-seed/demo
```

### **Escenario 3: Solo Configuración Base (Sin Demo)**
```bash
# 1. Eliminar TODO
DELETE /api/dev-seed/nuke

# 2. Solo recrear datos del sistema
POST /api/dev-seed/system

# Ahora puedes crear tu empresa y empleados manualmente
```

---

## 🛡️ Garantías de Seguridad

### **ResetDemo**:
✅ **Nunca elimina** el usuario admin@kaiconstrucciones.cr  
✅ **Nunca elimina** la empresa Kai Construcciones  
✅ **Nunca elimina** los roles del sistema  
✅ **Nunca elimina** los tipos base (permisos, horarios, deducciones estatutarias)  

### **Nuke**:
⚠️ **Elimina absolutamente TODO sin excepciones**  
⚠️ Solo usar cuando estés 100% seguro  

---

## 📊 Ejemplo de Uso en Desarrollo

```bash
# Día 1: Generar datos demo iniciales
POST /api/dev-seed/demo

# ... trabajar y probar el sistema ...

# Día 2: Datos demo están sucios, quiero limpiarlos
DELETE /api/dev-seed/reset-demo

# Regenerar datos demo limpios
POST /api/dev-seed/demo

# ... trabajar y probar ...

# Día 3: Necesito cambiar configuración base (ej: roles)
DELETE /api/dev-seed/nuke
POST /api/dev-seed/system
POST /api/dev-seed/demo
```

---

## ⚠️ Notas Importantes

### **Sobre ResetDemo**:
1. ✅ Es **seguro** ejecutarlo múltiples veces
2. ✅ Conserva **toda la configuración base**
3. ✅ El admin puede seguir iniciando sesión
4. ✅ No necesitas ejecutar `/system` después
5. ✅ Puedes ejecutar `/demo` inmediatamente después

### **Sobre Nuke**:
1. ⚠️ **Peligroso** - Elimina TODO
2. ⚠️ Requiere ejecutar `/system` después
3. ⚠️ El admin dejará de existir
4. ⚠️ Kai Construcciones dejará de existir
5. ⚠️ Solo usar cuando quieras **empezar desde cero**

---

## 🎯 Recomendación Final

**Para desarrollo normal**: Usa `ResetDemo`  
**Para cambios estructurales**: Usa `Nuke` + `System` + `Demo`  
**Para producción**: **NO USES NINGUNO** 🚫

---

## 📝 Código de Preservación en ResetDemo

```csharp
// Admin preservado
var adminEmail = "admin@kaiconstrucciones.cr";
var adminPerson = await _db.People
    .AsNoTracking()
    .FirstOrDefaultAsync(p => p.Email == adminEmail && p.DeletedAt == null);

// Empresa preservada
var kaiCompanyUuid = Guid.Parse("019B68D3-D359-79F9-8B9B-78BF4685A07A");

// Deducciones estatutarias preservadas
var systemDeductionCodes = new[]
{
    "CCSS_SEM",
    "CCSS_IVM",
    "BANCO_POPULAR_EMP",
    "CCSS_BPOP_TOTAL",
    "RENTA",
    "CCSS_SEM_EMPLOYER",
    "CCSS_IVM_EMPLOYER",
    "BANCO_POPULAR_PATRONO"
};

// Tipos de ingresos preservados: BASE, OT, HOLIDAY, BONUS
// Tipos de permisos preservados: VAC, INC, PPAG, PNPAG, SUSP
// Horarios preservados: Jornada Diurna, Mixta, Nocturna
// Roles preservados: Admin, RRHH, Director, Colaborador
```

---

**Estado**: ✅ Implementado y Compilado Correctamente  
**Endpoints Disponibles**:
- `DELETE /api/dev-seed/reset-demo` - Limpieza selectiva
- `DELETE /api/dev-seed/nuke` - Limpieza total
- `POST /api/dev-seed/system` - Recrear datos del sistema
- `POST /api/dev-seed/demo` - Generar datos demo
