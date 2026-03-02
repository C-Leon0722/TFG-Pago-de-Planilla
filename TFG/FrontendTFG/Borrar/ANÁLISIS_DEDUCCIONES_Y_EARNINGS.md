# ?? ANÁLISIS COMPLETO: ESTRUCTURA DE BASE DE DATOS Y DEDUCCIONES/BONIFICACIONES

## 1. MAPEO COMPLETO DE TABLAS (DbSet)

### **Tablas de Autenticación & Seguridad**
```
? Account             - Cuentas de usuario
? AccountCredential   - Contraseñas encriptadas
? AccountToken        - Tokens JWT y refresh
? Role                - Roles del sistema
```

### **Tablas de Datos Maestros**
```
? Person              - Información personal (Nombre, Email, Cédula)
? Company             - Empresas del sistema
? Department          - Departamentos
? JobPosition         - Puestos de trabajo
? LeaveType           - Tipos de solicitudes (Vacaciones, Permisos, Incapacidades)
```

### **Tablas de Empleados**
```
? Employee            - Relación Persona-Departamento-Puesto
? EmploymentContract  - Contrato laboral (Salario base, Frequency)
? WorkSchedule        - Horarios de trabajo
? Attendance          - Asistencia (Check-in/out)
```

### **Tablas de Ingresos & Deducciones** ??
```
? EarningType         - Tipos de ingresos (Bono, Comisión, Horas Extras, etc.)
? DeductionType       - Tipos de deducciones (CAJA, Seguro, Préstamo, etc.)
? EmployeeDeduction   - DEDUCCIONES POR EMPLEADO (Tabla Clave)
? PayslipEarning      - Ingresos en la nómina
? PayslipDeduction    - Deducciones en la nómina
```

### **Tablas de Nómina**
```
? PayrollCalendar     - Calendario de pago (Mensual, Quincenal, etc.)
? PayrollPeriod       - Período de pago
? PayrollRun          - Ejecución de nómina
? Payslip             - Colilla de pago
```

### **Tablas de Permisos & Solicitudes**
```
? LeaveRequest        - Solicitudes (Vacaciones, Permisos, Incapacidades)
? LeaveAttachment     - Archivos adjuntos (Comprobantes médicos)
```

### **Tablas de Horas Extras & Bonificación**
```
? OvertimeRequest     - Solicitudes de horas extras
? OvertimeEntry       - Detalles de horas extras aprobadas
? BonusRecord         - BONIFICACIÓN/AGUINALDO POR EMPLEADO (Tabla Clave)
```

### **Tablas de Liquidación**
```
? Termination         - Liquidación al salir (Cesantía, Preaviso, etc.)
```

### **Tablas de Otros**
```
? Holiday             - Días feriados
```

---

## 2. CÓMO SE APLICAN LAS DEDUCCIONES ??

### **Flujo de Aplicación de Deducciones**

```mermaid
graph TD
    A["EmployeeDeduction<br/>(Tabla Maestra)"] -->|Vinculada a| B["Empleado"]
    A -->|Vinculada a| C["DeductionType"]
    A -->|Propiedades| D["Amount: decimal<br/>Frequency: Por período<br/>Status: Activa/Inactiva"]
    
    D -->|Se aplica en| E["PayrollRun<br/>(Ejecución Nómina)"]
    E -->|Genera| F["Payslip<br/>(Colilla)"]
    F -->|Contiene| G["PayslipDeduction<br/>(Deducción aplicada)"]
```

### **Tabla: EmployeeDeduction** ??
```csharp
public class EmployeeDeduction
{
    public Guid Uuid { get; set; }
    
    // Relaciones
    public Guid EmployeeUuid { get; set; }        // ¿A quién se deduce?
    public Guid DeductionTypeUuid { get; set; }   // ¿Qué tipo?
    
    // Valores
    public decimal Amount { get; set; }           // ¿Cuánto?
    public string Frequency { get; set; }         // MONTHLY, BIWEEKLY, etc.
    public string Status { get; set; }            // Active, Inactive
    
    // Auditoría
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

### **Tabla: DeductionType**
```csharp
public class DeductionType
{
    public Guid Uuid { get; set; }
    public string Code { get; set; }              // "CAJA", "SEGURO", "PRESTAMO"
    public string Name { get; set; }
    public string Description { get; set; }
    public string Scope { get; set; }             // EMPLOYEE, COMPANY
    public decimal DefaultAmount { get; set; }
}
```

### **¿Cómo se aplica una deducción en nómina?**

1. **Crear tipo de deducción** (Sistema Admin)
   ```
   DeductionType: "CAJA" - $5,000 mensuales
   ```

2. **Asignar al empleado** (RRHH)
   ```
   EmployeeDeduction:
   - Empleado: Juan
   - Deduction Type: CAJA
   - Amount: $5,000
   - Frequency: MONTHLY
   - Status: Active
   ```

3. **Ejecutar nómina** (PayrollRun)
   - Sistema busca todas las `EmployeeDeduction` ACTIVAS
   - Valida que la frecuencia coincida con el período
   - Crea una `PayslipDeduction` en la colilla

4. **Ver en Payslip**
   ```
   Payslip:
   - Gross Earnings: $50,000
   - PayslipDeduction (CAJA): -$5,000
   - Net: $45,000
   ```

---

## 3. CÓMO SE APLICAN LOS INGRESOS/BONIFICACIONES ??

### **Tabla: PayslipEarning** ??
```csharp
public class PayslipEarning
{
    public Guid Uuid { get; set; }
    public Guid PayslipUuid { get; set; }         // En qué colilla
    public Guid EarningTypeUuid { get; set; }      // Qué tipo (Bono, Comisión, etc.)
    
    public decimal Units { get; set; }            // Cantidad (ej: 10 horas)
    public decimal Rate { get; set; }             // Tarifa (ej: $500/hora)
    public decimal Amount { get; set; }           // Total = Units * Rate
}
```

### **Tabla: EarningType**
```csharp
public class EarningType
{
    public Guid Uuid { get; set; }
    public string Code { get; set; }              // "BONUS", "OVERTIME", "COMMISSION"
    public string Name { get; set; }
    public string Description { get; set; }
    public bool IsTaxable { get; set; }
}
```

### **Tabla: BonusRecord (Aguinaldo)** ??
```csharp
public class BonusRecord
{
    public Guid Uuid { get; set; }
    public Guid EmployeeUuid { get; set; }        // ¿A quién?
    
    public int Year { get; set; }                 // Año del aguinaldo
    public decimal BaseAmount { get; set; }       // Salario promedio
    public decimal BonusAmount { get; set; }      // Total aguinaldo
    public bool IsPaid { get; set; }              // ¿Pagado?
    public DateTime? PaidDate { get; set; }
}
```

### **¿Cómo se AGREGAN ingresos/bonus?**

#### **Opción 1: Bono Manual en Nómina** ??
```csharp
// En PayrollRun (Ejecución Nómina)
// Se crea PayslipEarning manualmente:

PayslipEarning:
- Payslip: Juan (Período Oct)
- EarningType: BONUS
- Units: 1
- Rate: $10,000
- Amount: $10,000
```

#### **Opción 2: Horas Extras** ?
```csharp
// Employee registra:
OvertimeRequest:
- Employee: Juan
- HoursRequested: 5
- Status: PENDING

// Director aprueba:
OvertimeEntry:
- OvertimeRequest: Juan's
- HoursApproved: 5
- RateType: 1.5X (50% adicional)

// PayrollRun calcula:
PayslipEarning:
- EarningType: OVERTIME
- Units: 5
- Rate: $500 * 1.5 = $750/hora
- Amount: $3,750
```

#### **Opción 3: Aguinaldo/Bonus** ??
```csharp
// Sistema calcula automáticamente:
BonusRecord:
- Employee: Juan
- Year: 2024
- BaseAmount: $50,000 (promedio)
- BonusAmount: $50,000 (equivale a 1 mes)
- IsPaid: FALSE

// RRHH marca como pagado:
BonusRecord.IsPaid = TRUE
BonusRecord.PaidDate = DateTime.Now

// Se genera Payslip extra o se incluye en nómina
```

---

## 4. ANÁLISIS: ¿SE USAN TODAS LAS TABLAS?

### **Tablas COMPLETAMENTE UTILIZADAS** ?
```
? Account, AccountCredential, AccountToken  - Autenticación
? Person, Employee, Department             - Datos base
? LeaveRequest, LeaveType, LeaveAttachment - Solicitudes
? Attendance                                 - Asistencia
? PayrollCalendar, PayrollPeriod, PayrollRun, Payslip - Nómina
? PayslipDeduction, PayslipEarning         - Detalles nómina
? EmployeeDeduction, DeductionType         - Deducciones
? EarningType                               - Tipos de ingreso
? BonusRecord                               - Aguinaldo
? Termination                               - Liquidación
? Role                                      - Roles
? Holiday                                   - Feriados
```

### **Tablas PARCIALMENTE UTILIZADAS** ??
```
?? OvertimeRequest, OvertimeEntry
   - Se registran en BD
   - Se usan para cálculo en nómina
   - FALTA: Página dedicada para gestión de horas extras
   
?? EmploymentContract
   - Se crea con empleado
   - Se usa para salario base
   - FALTA: CRUD para modificar contratos existentes
   
?? WorkSchedule
   - Se vincula a contrato
   - FALTA: Página para crear/editar horarios
```

### **Tablas NO UTILIZADAS EN FRONTEND** ?
```
? Company (solo 1 hard-coded)
   - Multi-empresa no implementada
   
? AccountToken (backend only)
   - Gestión transparente para usuario

? AccountCredential (backend only)
   - Encriptación transparente
```

---

## 5. FLUJO COMPLETO: DEDUCCIÓN + EARNING EN NÓMINA

```
???????????????????????????????????????????????????????????????
?           PASOS PARA CREAR NÓMINA CON TODO                  ?
???????????????????????????????????????????????????????????????

1?? SETUP INICIAL (RRHH)
   ??? DeductionType (CAJA, SEGURO, PRESTAMO)
   ??? EarningType (BONUS, OVERTIME, COMMISSION)
   ??? Employee (Crear empleados)
   ??? EmploymentContract (Salario base)

2?? CONFIGURAR DEDUCCIONES (RRHH)
   ??? EmployeeDeduction: Juan ? CAJA $5,000/mes

3?? REGISTRAR HORAS EXTRAS (Colaborador/Director)
   ??? OvertimeRequest: Juan solicita 5 horas
   ??? Director aprueba: OvertimeEntry

4?? EJECUTAR NÓMINA (RRHH)
   ??? PayrollRun.Execute()
   ?   ??? Buscar todas las EmployeeDeduction ACTIVAS
   ?   ??? Buscar OvertimeEntry aprobadas
   ?   ??? Buscar otros earnings manuales
   ?   ??? Crear Payslip para cada empleado
   ?
   ??? Para Juan:
       ??? Payslip creado
       ??? PayslipEarning:
       ?   ??? Base Salary: $50,000
       ?   ??? Overtime: $3,750 (5 horas x $750)
       ?   ??? Total: $53,750
       ?
       ??? PayslipDeduction:
           ??? CAJA: -$5,000
           ??? Total Deductions: -$5,000
           
       ??  NET PAY = $53,750 - $5,000 = $48,750

5?? VER COLILLA (Colaborador)
   ??? MisColillas ? Descargar PDF con detalles
```

---

## 6. PUNTOS CLAVE IMPLEMENTADOS

### **Deducciones** ?
- [x] Crear tipos de deducción
- [x] Asignar deducción a empleado (con frecuencia)
- [x] Aplicar automáticamente en nómina
- [x] Mostrar en colilla
- [x] CRUD completo

### **Earnings/Bonificaciones** ?
- [x] Crear tipos de ingreso
- [x] Registrar horas extras (OvertimeRequest)
- [x] Aprobar horas extras
- [x] Calcular pago automáticamente
- [x] Mostrar en colilla
- [x] Aguinaldo (BonusRecord)

### **Falta Agregar/Mejorar** ??
1. **Página de Horas Extras** - Interface para gestionar OvertimeRequest/Entry
2. **Página de Modificación de Contratos** - EmploymentContract CRUD
3. **Página de Horarios de Trabajo** - WorkSchedule CRUD
4. **Bonos Manuales por Nómina** - Interface para agregar earnings ad-hoc
5. **Reporte de Horas Extras** - Exportar datos de overtime

---

## 7. RELACIONES CLAVE

```
DEDUCCIÓN POR EMPLEADO:
Employee ?? EmployeeDeduction ?? DeductionType
                        ?
                    PayrollRun
                        ?
                Payslip ? PayslipDeduction

EARNING EN NÓMINA:
OvertimeRequest ? OvertimeEntry
                     ?
                 PayrollRun
                     ?
      Payslip ? PayslipEarning (OVERTIME)
      
      O
      
Manual Bonus:
Admin ? Crea PayslipEarning directamente en Payslip

AGUINALDO:
Employee ?? BonusRecord (Year)
                ?
         IsPaid, PaidDate
```

---

## 8. CÓMO AGREGAR UN BONUS A UN USUARIO

### **Opción A: Bonus Manual en Nómina Existente**
```
1. Ir a /nomina
2. Seleccionar período y empleado
3. AGREGAR BOTÓN: "Agregar Earning"
4. Seleccionar tipo (BONUS, COMMISSION, etc.)
5. Ingresar monto
6. Guardar
7. Se crea PayslipEarning
8. Se recalcula total
```

### **Opción B: Crear Earning por Período**
```
Endpoint POST /api/payslip/{uuid}/earnings

{
  "EarningTypeUuid": "guid",
  "Units": 1,
  "Rate": 10000,
  "Description": "Bono por desempeño"
}
```

### **Opción C: Aguinaldo (ya implementado)**
```
1. Ir a /aguinaldo
2. Año automático
3. Sistema calcula: BaseAmount = Salario promedio
4. BonusAmount = BaseAmount (1 mes)
5. RRHH marca como "Pagado"
```

---

## CONCLUSIÓN

La base de datos está **bien estructurada** con todas las tablas necesarias:
- ? Deducciones automáticas por empleado
- ? Ingresos/Earnings en nómina  
- ? Horas extras y aguinaldo
- ? Liquidación

**Lo que falta en Frontend:**
1. Interface para gestionar Horas Extras (OvertimeRequest/Entry)
2. Interface para agregar bonos/earnings manuales a nómina
3. Interface para modificar contratos laborales
4. Interface para gestionar horarios de trabajo

¿Te gustaría que implemente alguno de estos módulos faltantes?
