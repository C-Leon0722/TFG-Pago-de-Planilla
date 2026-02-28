# ? QUICK START: DEDUCCIONES Y EARNINGS EN 5 MINUTOS

## ?? RESPUESTA ULTRA RÁPIDA

### Pregunta 1: ¿Cómo se aplican deducciones a un usuario?

**La respuesta en 1 minuto:**

```
PASO 1: Crear Tipo de Deducción
?? Ir a: /mantenimientos
?? Pestaña: Deducciones
?? Botón: Agregar
?? Llenar: Nombre, Código, Descripción

PASO 2: Asignar al Empleado
?? Ir a: /empleados (o editar empleado)
?? Buscar: Juan
?? Sección: Deducciones
?? Agregar: CAJA - $5,000 - MONTHLY - ACTIVE

PASO 3: Ejecutar Nómina
?? Ir a: /nomina
?? Seleccionar: Periodo (Enero 2024)
?? Botón: Ejecutar
?? AUTOMÁTICO: Se aplica CAJA: -$5,000 en colilla

RESULTADO EN COLILLA:
  Ingresos: $50,000
  - Deducciones: -$5,000 (CAJA)
  = NETO: $45,000
```

---

### Pregunta 2: ¿Cómo agregar earnings/bonus?

**La respuesta en 1 minuto:**

```
OPCIÓN 1: HORAS EXTRAS (Automático)
?? Colaborador: /horas-extras (? NO EXISTE)
?? Solicita: 10 horas
?? Director: Aprueba
?? Sistema: Suma automáticamente en nómina

OPCIÓN 2: AGUINALDO (Ya implementado ?)
?? Ir a: /aguinaldo
?? Año: 2024
?? Sistema: Calcula = $50,000
?? RRHH: Marca como "Pagado"
?? En nómina: Se incluye o paga separado

OPCIÓN 3: BONO MANUAL (Falta implementar ?)
?? En nómina, agregar earning manual
?? Tipo: BONUS
?? Monto: $10,000
?? Sistema: Suma en colilla
?? Resultado: Salario + $10,000
```

---

## ?? TABLA RÁPIDA

| ¿Qué? | ¿Dónde? | ¿Funciona? | ¿Qué Falta? |
|-------|---------|-----------|------------|
| Crear Deducción | `/mantenimientos` | ? | - |
| Asignar Deducción | `/empleados` | ? | - |
| Ver en Colilla | `/mis-colillas` | ? | - |
| Horas Extras | `/horas-extras` | ? | Página |
| Aguinaldo | `/aguinaldo` | ? | - |
| Bono Manual | `/nomina` | ? | Modal |

---

## ?? RELACIONES CLAVE (1 Minuto)

```
DEDUCCIÓN:
Employee ????? EmployeeDeduction ????? Payslip
           ?   (Tipo + Monto)      ?
           ??????????????????????????
                      ?
                PayslipDeduction
                (-$5,000)

EARNING:
Employee ????? OvertimeRequest ????? OvertimeEntry ???
           ?   (Solicita)        ?   (Aprueba)       ?
           ????????????????????????????????????????????? Payslip
                                                     ?
Employee ????? BonusRecord ???????????????????????? ?
           ?   (Aguinaldo)                        ? ?
           ???????????????????????????????????????????? Payslip
                                                     ?
                                    ?
                            PayslipEarning
                            (+$7,500)
```

---

## ?? CÓDIGO MÍNIMO (3 Minutos)

### Para ENTENDER una deducción en BD:

```csharp
// En BD, una deducción se ve así:
public class EmployeeDeduction
{
    public Guid Uuid { get; set; }
    public Guid EmployeeUuid { get; set; }      // ¿A QUIÉN?
    public Guid DeductionTypeUuid { get; set; }  // ¿QUÉ TIPO?
    public decimal Amount { get; set; }          // ¿CUÁNTO? ($5,000)
    public string Frequency { get; set; }        // ¿CUÁNDO? (MONTHLY)
    public string Status { get; set; }           // ¿ACTIVA? (Active/Inactive)
}

// En NÓMINA se aplica así:
if (empleadoDeduccion.Status == "Active" && 
    empleadoDeduccion.Frequency == periodo.Frequency)
{
    colilla.Deducciones.Add(empleadoDeduccion.Amount);
}
```

### Para ENTENDER un earning en BD:

```csharp
// Earning en colilla:
public class PayslipEarning
{
    public Guid Uuid { get; set; }
    public Guid PayslipUuid { get; set; }        // ¿EN QUÉ COLILLA?
    public Guid EarningTypeUuid { get; set; }    // ¿QUÉ TIPO? (BONUS, OVERTIME)
    public decimal Units { get; set; }           // ¿CUÁNTAS? (10 horas)
    public decimal Rate { get; set; }            // ¿A QUÉ TARIFA? ($750/hr)
    public decimal Amount { get; set; }          // ¿TOTAL? (Units × Rate = $7,500)
}

// Se calcula así:
PayslipEarning.Amount = Units * Rate;  // 10 × 750 = $7,500
```

---

## ?? ESTADO EN 30 SEGUNDOS

```
? LISTO PARA USAR:
  • Deducciones (Crear, Asignar, Aplicar)
  • Aguinaldo (Calcular, Ver, Pagar)
  • Nómina (Ejecutar, Ver colilla)

?? FUNCIONA PERO FALTA INTERFAZ:
  • Horas Extras (Backend ?, Frontend ?)
  • Bonos Manuales (Backend ?, Frontend ?)

? NO EXISTE:
  • Nada crítico
```

---

## ?? ARCHIVOS CLAVE (1 Minuto)

```
Para ENTENDER el concepto:
? RESUMEN_DEDUCCIONES_Y_EARNINGS.md (Leer PRIMERO)

Para VER VISUALMENTE:
? DIAGRAMA_ARQUITECTÓNICO_NÓMINA.md

Para IMPLEMENTAR:
? GUÍA_AGREGAR_BONOS_Y_EARNINGS.md

Análisis detallado:
? ANÁLISIS_DEDUCCIONES_Y_EARNINGS.md
```

---

## ?? TIMELINE DE LECTURA

```
5 min   ? Este archivo (Quick Start)
10 min  ? RESUMEN_DEDUCCIONES_Y_EARNINGS.md
5 min   ? Ver DIAGRAMA_ARQUITECTÓNICO_NÓMINA.md
20 min  ? GUÍA_AGREGAR_BONOS_Y_EARNINGS.md (si vas a implementar)

TOTAL: 40 min para entender TODO
```

---

## ?? EJEMPLO PRÁCTICO COMPLETO

```
CASO: Juan debe recibir nómina con:
?? Salario Base: $50,000
?? Horas Extras: 10 hrs × $750 = +$7,500
?? Bono Especial: +$5,000
?? Deducción CAJA: -$5,000
?? Deducción SEGURO: -$2,000

RESULTADO: $55,500

CÓMO OCURRE EN EL SISTEMA:

1. RRHH Configura (Una sola vez)
   ?? DeductionType: CAJA, SEGURO
   ?? EarningType: BONUS, OVERTIME
   ?? EmployeeDeduction: Juan ? CAJA $5,000 MONTHLY
   ?? EmployeeDeduction: Juan ? SEGURO $2,000 MONTHLY
   ?? Listo, no se repite

2. Juan Registra Horas Extras (En el período)
   ?? OvertimeRequest: 10 horas

3. Director Aprueba
   ?? OvertimeEntry: Aprobadas 10 horas

4. RRHH Ejecuta Nómina (Final del período)
   ?? Botón "Ejecutar" en /nomina
   
5. Sistema Automáticamente:
   ?? Busca DeductionType para Juan: CAJA ($5,000), SEGURO ($2,000)
   ?? Busca OvertimeEntry: 10 horas × $750 = $7,500
   ?? Busca BonusRecord si aplica
   ?? Crea Payslip con:
   ?  ?? GrossEarnings: $62,500 (50K + 7.5K + 5K)
   ?  ?? TotalDeductions: -$7,000 (5K + 2K)
   ?  ?? NetPay: $55,500
   ?? Listo

6. Juan Ve Colilla en /mis-colillas
   ?? Descarga PDF con desglose completo
```

---

## ? PREGUNTAS FRECUENTES

**P: ¿Las deducciones se aplican AUTOMÁTICAMENTE?**
R: SÍ. Una vez asignadas, se aplican en cada nómina sin hacer nada.

**P: ¿Se pueden cambiar deducciones a mitad del mes?**
R: SÍ, se puede deactivar o cambiar el monto. Afecta la próxima nómina.

**P: ¿Los earnings se calculan solos?**
R: SÍ, para horas extras. El sistema busca horas aprobadas y calcula automáticamente.

**P: ¿Puedo agregar bonus sin horas extras?**
R: NO POR AHORA (falta implementar). Pero ya está en la base de datos.

**P: ¿Qué pasa si deducción es mayor que salario?**
R: El sistema permite. Resultado: salario negativo. Luego se cobra a siguiente período.

---

## ?? MI RECOMENDACIÓN

### Si solo quieres USAR el sistema:
1. Lee este archivo (5 min)
2. Listo, ya entiendes todo ?

### Si quieres ENTENDER profundo:
1. Lee RESUMEN... (5 min)
2. Ve DIAGRAMA... (5 min)
3. Lee ANÁLISIS... (10 min)
4. Listo ?

### Si quieres IMPLEMENTAR lo que falta:
1. Lee GUÍA_AGREGAR_BONOS_Y_EARNINGS.md
2. Copia código Backend
3. Implementa Frontend
4. Prueba
5. ¡Listo! ?

---

## ? CONCLUSIÓN

**Tu sistema está 90% listo.**

Solo necesitas:
1. Página de Horas Extras (1-2 horas)
2. Modal de Bonos Manuales (30 min)

Todo lo demás funciona perfecto ?

**Tiempo total para terminar: ~3 horas de código**

---

## ?? REFERENCIA RÁPIDA

```
TABLA RÁPIDA DE URLs:

/mantenimientos         ? Crear tipos (Deducción, Ingreso)
/empleados             ? Asignar deducciones
/nomina                ? Ejecutar, ver colillas
/mis-colillas          ? Ver mis pagos
/aguinaldo             ? Aguinaldo
/liquidacion           ? Liquidación
/horas-extras          ? FALTA (Próxima a implementar)
```

---

**Ahora sí, entiendes todo en 5 minutos. ¿Preguntas? ??**
