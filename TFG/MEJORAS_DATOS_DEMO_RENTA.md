# 📊 MEJORAS EN DATOS DEMO - TRAMOS DE RENTA Y HORAS EXTRA

## 🎯 OBJETIVO

Ajustar los datos demo para:
1. **Reflejar correctamente los 5 tramos de RENTA** establecidos en Costa Rica
2. **Generar horas extra en múltiples períodos históricos** para visualización realista en colillas
3. **Mostrar cómo las horas extra impactan el cálculo de RENTA** (sube el bruto mensual)

---

## 📋 TRAMOS DE RENTA 2026 (Costa Rica)

| Tramo | Desde | Hasta | Tasa |
|-------|-------|-------|------|
| **0** | ₡0 | ₡918.000 | **0%** (Exento) |
| **1** | ₡918.001 | ₡1.347.000 | **10%** sobre exceso |
| **2** | ₡1.347.001 | ₡2.364.000 | **15%** sobre exceso |
| **3** | ₡2.364.001 | ₡4.727.000 | **20%** sobre exceso |
| **4** | > ₡4.727.000 | - | **25%** sobre exceso |

---

## 👥 EMPLEADOS DEMO AJUSTADOS

### **1. Andres Segura (Director) - TRAMO 3**

```
Salario base: ₡2.500.000/mes
Jornada: Diurna (48h semanales)
Antigüedad: 3 años

CÁLCULO DE RENTA MENSUAL:
━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Tramo 0 (₡0 - ₡918.000):
  ₡918.000 × 0% = ₡0

Tramo 1 (₡918.001 - ₡1.347.000):
  ₡429.000 × 10% = ₡42.900

Tramo 2 (₡1.347.001 - ₡2.364.000):
  ₡1.017.000 × 15% = ₡152.550

Tramo 3 (₡2.364.001 - ₡2.500.000):
  ₡136.000 × 20% = ₡27.200

RENTA MENSUAL: ₡222.650
RENTA POR QUINCENA: ~₡111.325
```

**Perfil:** Sin horas extra, muy puntual. Salario alto en TRAMO 3.

---

### **2. Carlos Fonseca (RRHH) - TRAMO 2**

```
Salario base: ₡1.750.000/mes
Jornada: Diurna (48h semanales)
Antigüedad: 2.5 años

CÁLCULO DE RENTA MENSUAL (base):
━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Tramo 0: ₡918.000 × 0% = ₡0
Tramo 1: ₡429.000 × 10% = ₡42.900
Tramo 2: ₡403.000 × 15% = ₡60.450

RENTA MENSUAL BASE: ₡103.350

CON HORAS EXTRA (~6h/período = 12h/mes):
━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Bruto con HE: ₡1.750.000 + ~₡72.000 = ₡1.822.000
RENTA MENSUAL CON HE: ₡114.150 (+₡10.800)

RENTA POR QUINCENA: ~₡51.700 - ₡57.100
```

**Perfil:** Hace horas extra ocasionales (6h promedio por quincena). Demuestra cómo las HE aumentan la RENTA.

---

### **3. Mario Fanseca (Colaborador Mixto) - TRAMO 1**

```
Salario base: ₡980.000/mes
Jornada: Mixta (42h semanales)
Antigüedad: 2 años

CÁLCULO DE RENTA MENSUAL (base):
━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Tramo 0: ₡918.000 × 0% = ₡0
Tramo 1: ₡62.000 × 10% = ₡6.200

RENTA MENSUAL BASE: ₡6.200

CON HORAS EXTRA (~4h/período = 8h/mes):
━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Bruto con HE: ₡980.000 + ~₡35.000 = ₡1.015.000
RENTA MENSUAL CON HE: ₡9.700 (+₡3.500)

RENTA POR QUINCENA: ~₡3.100 - ₡4.850
```

**Perfil:** Jornada mixta, hace algunas horas extra. RENTA baja pero visible.

---

### **4. Wilberth Segura (Asistente) - TRAMO 0**

```
Salario base: ₡650.000/mes
Jornada: Diurna (48h semanales)
Antigüedad: 6 meses

CÁLCULO DE RENTA MENSUAL:
━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Tramo 0: ₡650.000 < ₡918.000
RENTA: ₡0 (EXENTO)

RENTA POR QUINCENA: ₡0
```

**Perfil:** Salario bajo, **NO paga RENTA**. Demuestra la exención del tramo 0.

---

### **5. Luis Sanchez (Colaborador Senior) - TRAMO 1 → TRAMO 2 (con HE)**

```
Salario base: ₡1.250.000/mes
Jornada: Diurna (48h semanales)
Antigüedad: 3 años

CÁLCULO DE RENTA MENSUAL (base):
━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Tramo 0: ₡918.000 × 0% = ₡0
Tramo 1: ₡332.000 × 10% = ₡33.200

RENTA MENSUAL BASE: ₡33.200

CON HORAS EXTRA (10h/período = 20h/mes):
━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Bruto con HE: ₡1.250.000 + ~₡180.000 = ₡1.430.000
Tramo 0: ₡918.000 × 0% = ₡0
Tramo 1: ₡429.000 × 10% = ₡42.900
Tramo 2: ₡83.000 × 15% = ₡12.450

RENTA MENSUAL CON HE: ₡55.350 (+₡22.150)

RENTA POR QUINCENA: ~₡16.600 - ₡27.700
```

**Perfil:** Hace **MUCHAS horas extra** (10h promedio por quincena). **Salta de TRAMO 1 a TRAMO 2** debido a las HE. **Caso ideal para demostrar impacto de HE en RENTA**.

---

## 🔧 CAMBIOS TÉCNICOS IMPLEMENTADOS

### **1. Ajuste de Salarios Base**

```csharp
// ANTES
emp1: ₡2.500.000 // TRAMO 3 ✓
emp2: ₡1.750.000 // TRAMO 2 ✓
emp3: ₡980.000   // TRAMO 1 ✓
emp4: ₡380.000   // TRAMO 0 (muy bajo)
emp5: ₡1.200.000 // TRAMO 1

// AHORA
emp1: ₡2.500.000 // TRAMO 3 ✓
emp2: ₡1.750.000 // TRAMO 2 ✓
emp3: ₡980.000   // TRAMO 1 ✓
emp4: ₡650.000   // TRAMO 0 (más realista)
emp5: ₡1.250.000 // TRAMO 1 → TRAMO 2 con HE ✓
```

---

### **2. Nuevo Método `SeedOvertimeHistorical`**

#### **ANTES:** Solo 2 solicitudes de HE (recientes)
```csharp
await SeedOvertime(emp2.Employee.Uuid);  // 2 solicitudes
await SeedOvertime(emp3.Employee.Uuid);  // 2 solicitudes
await SeedOvertime(emp5.Employee.Uuid);  // 2 solicitudes
```

#### **AHORA:** Múltiples períodos históricos con variación
```csharp
// emp2: 10 períodos, 6 horas promedio
await SeedOvertimeHistorical(emp2.Employee.Uuid, periodCount: 10, avgHoursPerPeriod: 6);

// emp3: 8 períodos, 4 horas promedio
await SeedOvertimeHistorical(emp3.Employee.Uuid, periodCount: 8, avgHoursPerPeriod: 4);

// emp5: 15 períodos, 10 horas promedio (¡impacta RENTA!)
await SeedOvertimeHistorical(emp5.Employee.Uuid, periodCount: 15, avgHoursPerPeriod: 10);
```

#### **Características del nuevo método:**

1. **Variación realista:**
   ```csharp
   var hoursVariation = random.Next(-2, 3);
   var hours = Math.Max(2, avgHoursPerPeriod + hoursVariation);
   ```
   - No todas las quincenas tienen las mismas horas extra
   - Rango: `avgHoursPerPeriod ± 2 horas`

2. **Tipos de HE variados:**
   ```csharp
   var rateType = random.Next(100) < 70 
       ? OvertimeRateType.Extra15  // 70% de casos (1.5x)
       : OvertimeRateType.Double;  // 30% de casos (2.0x)
   ```

3. **Ratio de aprobación realista:**
   ```csharp
   var toApprove = (int)(allPending.Count * 0.75);  // 75% aprobadas
   ```

4. **Logs de debug:**
   ```csharp
   Console.WriteLine($"Horas extra seed: {createdCount} creadas, {approvedCount} aprobadas, {rejectedCount} rechazadas");
   ```

---

## 📊 RESULTADO ESPERADO EN COLILLAS

### **Colilla de Luis Sanchez (Quincena con HE)**

```
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
INGRESOS
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Salario Base (104h × ₡6.009,62)           ₡625.000,00
Horas Extra (10h × ₡6.009,62 × 1.5)       ₡90.144,30
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
BRUTO QUINCENA 1:                         ₡715.144,30

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
DEDUCCIONES
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
CCSS + Banco Popular                      ₡73.580,00
RENTA (estimada en Q1)                    ₡21.375,00  ← Estimación
Asociación Solidarista (5%)               ₡35.757,22
Ahorro Voluntario (3%)                    ₡21.454,33
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
TOTAL DEDUCCIONES:                        ₡152.166,55

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
NETO A PAGAR Q1:                          ₡562.977,75
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
QUINCENA 2 (AJUSTE)
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
INGRESOS
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Salario Base                              ₡625.000,00
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
BRUTO QUINCENA 2:                         ₡625.000,00
BRUTO MENSUAL REAL:                       ₡1.340.144,30

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
DEDUCCIONES
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
CCSS + Banco Popular                      ₡64.375,00
RENTA (ajustada en Q2)                    ₡33.978,65  ← AJUSTE
  (Real mensual ₡55.353,65 - Q1 ₡21.375)
Asociación Solidarista (5%)               ₡31.250,00
Ahorro Voluntario (3%)                    ₡18.750,00
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
TOTAL DEDUCCIONES:                        ₡148.353,65

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
NETO A PAGAR Q2:                          ₡476.646,35
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

VALIDACIÓN RENTA MENSUAL:
  Q1: ₡21.375,00
  Q2: ₡33.978,65
  ──────────────
  TOTAL: ₡55.353,65 ✓
```

**Nota:** La RENTA en Q2 es mayor porque:
1. El bruto mensual real (₡1.340.144) fue mayor que la estimación inicial (₡1.250.000 × 2 = ₡2.500.000 / 2)
2. Las horas extra de Q1 elevaron el bruto mensual
3. El sistema ajusta automáticamente en Q2 para que la suma mensual sea correcta

---

## 🎯 BENEFICIOS DE LOS CAMBIOS

### **1. Cobertura Completa de Tramos**

| Tramo | Empleado | Salario Base | RENTA Mensual |
|-------|----------|--------------|---------------|
| **0** | Wilberth | ₡650.000 | ₡0 (Exento) |
| **1** | Mario | ₡980.000 | ₡6.200 |
| **1→2** | Luis (con HE) | ₡1.250.000 + HE | ₡55.350 |
| **2** | Carlos | ₡1.750.000 | ₡103.350 |
| **3** | Andres | ₡2.500.000 | ₡222.650 |

✅ Todos los tramos relevantes están representados

---

### **2. Datos Históricos de Horas Extra**

**Antes:**
- Solo 2 períodos con HE por empleado
- Difícil visualizar tendencias

**Ahora:**
- 8-15 períodos con HE (según empleado)
- Datos en múltiples meses históricos
- Variación realista de horas

✅ Colillas históricas muestran HE de forma realista

---

### **3. Demostración de Impacto de HE en RENTA**

**Luis Sanchez es el caso estrella:**
```
Sin HE:  ₡1.250.000 → RENTA ₡33.200 (TRAMO 1)
Con HE:  ₡1.430.000 → RENTA ₡55.350 (TRAMO 2)

Diferencia: +₡22.150 de RENTA por ₡180.000 de HE
```

✅ Demuestra claramente cómo las HE impactan la progresividad del impuesto

---

### **4. Realismo en Datos Demo**

- **Aprobación 75%:** No todas las HE son aprobadas
- **Variación de horas:** ±2 horas del promedio
- **Mix de tasas:** 70% Extra (1.5x) / 30% Doble (2.0x)
- **Diferentes perfiles:** Desde ₡650k (exento) hasta ₡2.5M (tramo alto)

✅ Los datos parecen reales, no artificiales

---

## 🚀 CÓMO PROBAR

### **1. Regenerar Datos Demo**

```
GET /api/dev/hard-delete-demo
```

### **2. Login con Luis Sanchez (el caso interesante)**

```
Email: luis.senior@kai.cr
Password: Demo123!
```

### **3. Ver Colillas**

- Ve a **"Mis Colillas"**
- Verifica colillas de múltiples períodos
- Busca períodos con horas extra
- Observa cómo cambia la RENTA en Q2 cuando hay HE en Q1

### **4. Login como Admin/RRHH**

```
Email: carlos.rrhh@kai.cr
Password: Demo123!
```

- Ve a **"Nómina"** → **"Colillas Generadas"**
- Compara RENTA entre empleados:
  - **Wilberth:** ₡0 (exento)
  - **Mario:** ~₡3.100/quincena
  - **Luis:** ~₡16.600-₡27.700/quincena (variable por HE)
  - **Carlos:** ~₡51.700/quincena
  - **Andres:** ~₡111.325/quincena

### **5. Verificar Horas Extra en Base de Datos**

```sql
-- Ver distribución de HE por empleado
SELECT 
    e.FirstName + ' ' + e.LastName AS Empleado,
    COUNT(*) AS TotalSolicitudes,
    SUM(CASE WHEN ore.Status = 'APPROVED' THEN 1 ELSE 0 END) AS Aprobadas,
    SUM(CASE WHEN ore.Status = 'REJECTED' THEN 1 ELSE 0 END) AS Rechazadas,
    AVG(CASE WHEN ore.Status = 'APPROVED' THEN ote.Hours ELSE NULL END) AS HorasPromedio
FROM OvertimeRequest ore
JOIN OvertimeEntry ote ON ore.Uuid = ote.OvertimeRequestUuid
JOIN Employee emp ON ore.EmployeeUuid = emp.Uuid
JOIN Person e ON emp.PersonUuid = e.Uuid
GROUP BY e.FirstName, e.LastName
ORDER BY HorasPromedio DESC;
```

**Resultado esperado:**
```
Empleado          | TotalSolicitudes | Aprobadas | Rechazadas | HorasPromedio
------------------|------------------|-----------|------------|---------------
Luis Sanchez      | 15               | 11-12     | 3-4        | ~10h
Carlos Fonseca    | 10               | 7-8       | 2-3        | ~6h
Mario Fanseca     | 8                | 6         | 2          | ~4h
```

---

## ✅ CHECKLIST DE VALIDACIÓN

### **Tramos de RENTA**
- [ ] Wilberth NO paga RENTA (₡0 en colillas)
- [ ] Mario paga RENTA baja (~₡3.100/quincena)
- [ ] Luis paga RENTA variable (₡16k-₡27k según HE)
- [ ] Carlos paga RENTA media (~₡51k/quincena)
- [ ] Andres paga RENTA alta (~₡111k/quincena)

### **Horas Extra**
- [ ] Luis tiene 15 solicitudes de HE en períodos históricos
- [ ] Carlos tiene 10 solicitudes de HE
- [ ] Mario tiene 8 solicitudes de HE
- [ ] ~75% de solicitudes están aprobadas
- [ ] Horas varían entre períodos (no todas iguales)

### **Colillas**
- [ ] Colillas muestran "Horas Extra" en sección de ingresos
- [ ] Monto de HE = horas × tarifa horaria × 1.5 (o 2.0)
- [ ] RENTA se ajusta correctamente en Q2 cuando hay HE en Q1
- [ ] Suma mensual de RENTA = impuesto calculado correctamente

---

## 📝 NOTAS TÉCNICAS

### **¿Por qué Luis es el mejor ejemplo?**

1. **Salario en el límite:** ₡1.250.000 está cerca de ₡1.347.000 (límite de TRAMO 1)
2. **Muchas HE:** 10 horas por quincena = +₡180k mensual
3. **Salta de tramo:** Base en TRAMO 1, con HE pasa a TRAMO 2
4. **Impacto visible:** +₡22k de RENTA mensual por las HE

### **¿Por qué cambiar el salario de emp4?**

**Antes:** ₡380.000 (demasiado bajo, poco realista)
**Ahora:** ₡650.000 (más cercano al límite de exención, demuestra mejor el tramo 0)

Salarios menores a ₡500k son poco comunes para jornadas completas en Costa Rica.

---

## 🎉 CONCLUSIÓN

Los datos demo ahora:
- ✅ **Cubren todos los tramos de RENTA** (0 al 3)
- ✅ **Demuestran el impacto de HE en RENTA** (caso Luis)
- ✅ **Tienen datos históricos realistas** (15 períodos con HE)
- ✅ **Muestran variación natural** (horas, aprobaciones, etc.)
- ✅ **Permiten validar el cálculo progresivo** de RENTA en diferentes escenarios

**¡Los datos demo ahora son perfectos para demostrar el sistema de nómina completo!** 🚀
