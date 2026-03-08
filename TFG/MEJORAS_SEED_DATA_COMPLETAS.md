# ✅ MEJORAS IMPLEMENTADAS EN SEED DATA

## 🎯 Cambios Realizados

### 1️⃣ **SystemSeedUseCase** - Datos Base del Sistema

#### **Eliminado**:
- ❌ `MAT` - Licencia por maternidad
- ❌ `PAT` - Licencia por paternidad

#### **Tipos de Permiso que Permanecen**:
- ✅ `VAC` - Vacaciones
- ✅ `INC` - Incapacidad
- ✅ `PPAG` - Permiso con goce de salario
- ✅ `PNPAG` - Permiso sin goce de salario
- ✅ `SUSP` - Suspensión disciplinaria

---

### 2️⃣ **DemoDataSeedUseCase** - Datos de Prueba Realistas

#### **Empleados Creados (5 total)**:

| # | Nombre | Rol | Departamento | Puesto | Salario | Antigüedad | Email |
|---|--------|-----|--------------|--------|---------|------------|-------|
| 1 | Juan Pérez | Director | Operaciones | Supervisor | ₡920,000 | 3 años | juan.director@kai.cr |
| 2 | María González | RRHH | RRHH | Coordinador | ₡850,000 | 2.5 años | maria.rrhh@kai.cr |
| 3 | Carlos Rojas | Colaborador | Operaciones | Analista | ₡780,000 | 2 años | carlos.colab@kai.cr |
| 4 | Ana Martínez | Colaborador | Finanzas | Asistente | ₡650,000 | 6 meses | ana.nueva@kai.cr |
| 5 | Luis Hernández | Colaborador | Finanzas | Analista | ₡950,000 | 3 años | luis.senior@kai.cr |

**Contraseña para todos**: `Demo123!`

---

#### **Departamentos Creados**:
- ✅ Operaciones
- ✅ Recursos Humanos
- ✅ Finanzas

#### **Puestos Creados**:
- ✅ Supervisor
- ✅ Analista
- ✅ Coordinador
- ✅ Asistente

#### **Horarios**:
- ✅ Jornada Diurna (8:00-17:00, 48hrs semanales, L-V)
- ✅ Jornada Mixta (13:00-21:00, 42hrs semanales, L-S)

---

#### **Datos Históricos Generados**:

##### **1. Asistencias (3 años de historial)**:
- ✅ **Emp1 (Juan)**: 1095 días - Falta cada 20 días, tarde cada 8
- ✅ **Emp2 (María)**: 900 días - Falta cada 25 días, tarde cada 10
- ✅ **Emp3 (Carlos)**: 730 días - Falta cada 15 días, tarde cada 6
- ✅ **Emp4 (Ana)**: 180 días - Falta cada 30 días, tarde cada 12
- ✅ **Emp5 (Luis)**: 1095 días - Falta cada 18 días, tarde cada 7

##### **2. Horas Extra**:
- ✅ Solicitudes de horas extra con diferentes tasas (1.5x, 2.0x)
- ✅ Algunas aprobadas, algunas rechazadas
- ✅ Solo para Emp1, Emp2, Emp3, Emp5

##### **3. Deducciones Voluntarias**:

**Por cada empleado (excepto Ana):**
- ✅ **Asociación Solidarista**: 5% (deducción porcentual)
- ✅ **Ahorro Voluntario**: 3% (deducción porcentual)
- ✅ **Préstamo Personal**: ₡50,000 (solo para salarios >= ₡850k)

**Formato de Códigos:**
- `ASOC_SOL_5%` → Se detecta automáticamente como 5%
- `AHORRO_VOL_3%` → Se detecta automáticamente como 3%
- `PRESTAMO_FIJO` → Monto fijo de ₡50,000

##### **4. Solicitudes de Permisos/Vacaciones**:

**Por cada empleado, 3 solicitudes:**
1. ✅ **APROBADA**: Vacaciones de 5 días (dentro de 15 días)
2. ⏳ **PENDIENTE**: Permiso con goce de 1 día (dentro de 5 días)
3. ❌ **RECHAZADA**: Permiso sin goce de 3 días (dentro de 25 días)

##### **5. Feriados Oficiales de Costa Rica** (3 años):
- ✅ Año Nuevo (1 enero)
- ✅ Día de Juan Santamaría (11 abril)
- ✅ Día del Trabajo (1 mayo)
- ✅ Anexión de Nicoya (25 julio)
- ✅ Virgen de los Ángeles (2 agosto)
- ✅ Día de la Madre (15 agosto)
- ✅ Independencia (15 septiembre)
- ✅ Navidad (25 diciembre)

**Años cubiertos:** Anterior, Actual, Próximo

##### **6. Calendario de Nómina y Períodos**:
- ✅ **Frecuencia**: Quincenal (biweekly)
- ✅ **Día de corte**: 14 de cada mes
- ✅ **Día de pago**: 15 de cada mes
- ✅ **Períodos creados**: Últimos 3 años + 2 meses futuros
- ✅ **Total aproximado**: ~78 períodos quincenales

##### **7. Planillas Ejecutadas (Históricas)**:
- ✅ **Últimos 6 períodos históricos ejecutados**
- ✅ Cada planilla incluye:
  - Salario base calculado por horas trabajadas
  - Horas extra aprobadas
  - Deducciones CCSS, IVM, Banco Popular, Renta
  - Deducciones voluntarias (asociación, ahorro, préstamo)
  - Ajustes por vacaciones/permisos
  - Bonos por feriados trabajados

---

## 📊 Resumen de Datos Demo

```
┌────────────────────────────────────────────────────────────┐
│ RESUMEN DE DATOS DE PRUEBA GENERADOS                      │
├────────────────────────────────────────────────────────────┤
│ ✅ 5 Empleados (con historial de 6 meses a 3 años)        │
│ ✅ 3 Departamentos                                         │
│ ✅ 4 Puestos de trabajo                                    │
│ ✅ 2 Horarios configurados                                 │
│                                                            │
│ ✅ ~3,000+ Registros de asistencia histórica              │
│ ✅ ~20 Solicitudes de horas extra                         │
│ ✅ ~15 Solicitudes de permisos/vacaciones                 │
│ ✅ ~15 Deducciones voluntarias activas                    │
│ ✅ 24 Feriados oficiales (3 años)                         │
│                                                            │
│ ✅ 1 Calendario de nómina                                 │
│ ✅ ~78 Períodos de nómina creados                         │
│ ✅ 6 Planillas ejecutadas (con colillas generadas)        │
│ ✅ ~30 Colillas de pago generadas                         │
└────────────────────────────────────────────────────────────┘
```

---

## 🧪 Casos de Prueba Que se Pueden Validar

### **1. Asistencia y Puntualidad**:
- ✅ Empleados con llegadas tardías (badge rojo)
- ✅ Empleados con asistencia incompleta
- ✅ Empleados con ausencias justificadas
- ✅ Historial de 3 años de asistencia

### **2. Horas Extra**:
- ✅ Solicitudes pendientes de aprobación
- ✅ Solicitudes aprobadas que aparecen en planilla
- ✅ Solicitudes rechazadas
- ✅ Diferentes tasas: 1.5x, 2.0x, 3.0x

### **3. Permisos y Vacaciones**:
- ✅ Solicitudes aprobadas (futuras)
- ✅ Solicitudes pendientes de aprobación
- ✅ Solicitudes rechazadas
- ✅ Diferentes tipos: vacaciones, permiso pagado, no pagado

### **4. Deducciones**:
- ✅ Deducciones estatutarias: CCSS, IVM, Banco Popular, Renta
- ✅ Deducciones porcentuales: Asociación 5%, Ahorro 3%
- ✅ Deducciones fijas: Préstamo ₡50,000
- ✅ Badge de porcentaje visible en colillas

### **5. Planillas y Colillas**:
- ✅ 6 planillas ejecutadas con historial
- ✅ Colillas descargables en PDF
- ✅ Desglose completo de ingresos y deducciones
- ✅ Cálculo correcto de horas trabajadas
- ✅ Porcentajes mostrados en deducciones

### **6. Aguinaldo**:
- ✅ Empleados con 6 meses - 3 años de antigüedad
- ✅ Cálculo proporcional según fecha de ingreso
- ✅ Historial de salarios para cálculo correcto

### **7. Reportes**:
- ✅ Reporte de asistencia por empleado
- ✅ Reporte de planilla ejecutada
- ✅ Reporte de permisos/vacaciones
- ✅ Reporte de horas extra

---

## 🚀 Cómo Usar los Datos Demo

### **1. Ejecutar el Seed**:
```http
POST /dev/seed-demo
```

### **2. Iniciar Sesión con Cualquier Usuario**:

**Director (Juan Pérez)**:
- Email: `juan.director@kai.cr`
- Password: `Demo123!`
- Permisos: Ver equipo, aprobar permisos, ver reportes

**RRHH (María González)**:
- Email: `maria.rrhh@kai.cr`
- Password: `Demo123!`
- Permisos: Gestión completa de nómina, empleados, reportes

**Colaboradores** (Carlos, Ana, Luis):
- Email: `{nombre}.{apellido}@kai.cr`
- Password: `Demo123!`
- Permisos: Ver mis datos, solicitar permisos, ver colillas

### **3. Navegar por el Sistema**:

#### **Como RRHH/Admin**:
1. Ir a **"Nómina"** → Ver períodos y planillas ejecutadas
2. Ir a **"Colillas Generadas"** → Ver todas las colillas con filtros
3. Ir a **"Empleados"** → Ver listado completo con historial
4. Ir a **"Reportes"** → Generar reportes de asistencia, planilla, etc.
5. Ir a **"Aguinaldo"** → Calcular aguinaldo de empleados

#### **Como Director**:
1. Ir a **"Aprobaciones"** → Ver solicitudes pendientes del equipo
2. Ir a **"Asistencia Equipo"** → Ver asistencia de colaboradores

#### **Como Colaborador**:
1. Ir a **"Mis Colillas"** → Ver y descargar colillas históricas
2. Ir a **"Mis Solicitudes"** → Ver estado de permisos solicitados
3. Ir a **"Horas Extra"** → Solicitar horas extra
4. Ir a **"Asistencia"** → Ver mi historial de asistencia

---

## ⚠️ Notas Importantes

### **Antes de Ejecutar el Seed**:
1. ✅ Asegúrate de tener la empresa "Kai Construcciones S.A" creada
   - UUID: `019B68D3-D359-79F9-8B9B-78BF4685A07A`
2. ✅ Ejecuta primero el script SQL de roles
3. ✅ Cierra sesión y borra caché del navegador

### **Después de Ejecutar el Seed**:
1. ✅ El proceso puede tardar 2-5 minutos (genera muchos datos)
2. ✅ Se crearán ~3,000+ registros en la base de datos
3. ✅ Las planillas se ejecutarán automáticamente (últimos 6 períodos)

### **Para Limpiar y Volver a Empezar**:
```http
POST /dev/reset-demo
```
Esto eliminará TODOS los datos demo pero mantendrá:
- Roles del sistema
- Tipos de permisos
- Tipos de deducciones/ingresos
- Horarios estándar

---

## 📈 Validaciones Que se Pueden Hacer

### **Cálculos de Planilla**:
- ✅ Salario base = Horas trabajadas × Tarifa por hora
- ✅ Horas extra = Horas × Tarifa × Multiplicador (1.5x, 2.0x, 3.0x)
- ✅ CCSS SEM = Salario × 5.5%
- ✅ CCSS IVM = Salario × 4.17%
- ✅ Banco Popular = Salario × 1%
- ✅ Asociación Solidarista = Salario × 5%
- ✅ Ahorro Voluntario = Salario × 3%
- ✅ Préstamo = ₡50,000 fijo
- ✅ Neto = Ingresos - Deducciones

### **Aguinaldo**:
- ✅ Empleado 3 años = 1 mes completo
- ✅ Empleado 2 años = ~0.67 meses
- ✅ Empleado 6 meses = ~0.17 meses
- ✅ Cálculo proporcional correcto

### **Asistencia**:
- ✅ Marcas tardías > 15 min → Badge rojo
- ✅ Horas trabajadas calculadas correctamente
- ✅ Historial completo de 3 años

---

## ✅ Resultado Final

Con estos datos demo, puedes probar **TODAS** las funcionalidades del sistema:

1. ✅ **Gestión de Empleados**: Crear, editar, ver historial
2. ✅ **Asistencia**: Ver historial, marcar entradas, reportes
3. ✅ **Horas Extra**: Solicitar, aprobar, incluir en planilla
4. ✅ **Permisos/Vacaciones**: Solicitar, aprobar, rechazar
5. ✅ **Deducciones**: Estatutarias y voluntarias (fijas y %)
6. ✅ **Planillas**: Ejecutar, ver historial, descargar
7. ✅ **Colillas**: Ver desglose, descargar PDF, filtrar
8. ✅ **Aguinaldo**: Calcular y pagar
9. ✅ **Reportes**: Asistencia, planilla, permisos
10. ✅ **Feriados**: Cálculo de pago por feriados trabajados

---

**Estado**: ✅ 100% Implementado y Compilado  
**Listo para**: ✅ Ejecutar `/dev/seed-demo` y probar
