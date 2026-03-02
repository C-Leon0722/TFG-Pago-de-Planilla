# ?? DUDAS ESTRATÉGICAS PARA IMPLEMENTACIÓN SIN MODIFICAR BD

## PREGUNTAS CRÍTICAS

### 1. DEDUCCIONES PORCENTUALES

**Mi pregunta:** 
¿Cómo se pueden implementar deducciones porcentuales si `EmployeeDeduction.Amount` solo es un decimal fijo?

**Opciones viables sin modificar BD:**

**Opción A: Usar convención en DeductionType.Code**
```
¿Podrías usar códigos especiales para indicar tipo porcentual?
Ej: "CCSS_SEM" = porcentaje (ya existe)
    "DEDUCTION_5.5%" = indica que es 5.5% porcentual
    "DEDUCTION_FIXED_5000" = monto fijo

Entonces en PayrollUseCase, basado en Code, interpretaría si es % o monto?
```

**Opción B: Usar un patrón en Amount**
```
¿Se podría usar un valor negativo o en rango especial para indicar porcentaje?
Ej: Amount = -5.5 significa 5.5% porcentual (negativo = porcentaje)
    Amount = 5000 significa $5,000 fijo (positivo = monto)
```

**Opción C: Configuración en código (hardcoded)**
```
¿Se puede mantener un diccionario en el código que defina qué deducciones son porcentuales?

private static readonly Dictionary<string, (bool IsPercentage, decimal Value)> DeductionConfig = new()
{
    { "CCSS_SEM", (true, 5.5m) },
    { "CCSS_IVM", (true, 4.17m) },
    { "CAJA", (false, 0) },  // Fijo, se toma de BD
};
```

**Mi recomendación:** ¿Cuál de estas opciones te parece viable o hay otra que uses?

---

### 2. HORAS EXTRAS

**Mi pregunta:**
El campo `OvertimeEntry.HoursApproved` y `RateType` ¿ya permiten que se calcule automáticamente en nómina?

**Lo que entiendo:**
- `OvertimeRequest` ? Solicitud del colaborador ?
- `OvertimeEntry` ? Aprobación del director ?
- En `PayrollUseCase` ? Se buscan entries aprobadas ?
- Se calcula automáticamente: `HoursApproved * HourlyRate * Multiplier` ?

**Mi duda:**
¿La página `/horas-extras` sería SOLO interfaz de usuario para:
- Colaborador: Ver/crear `OvertimeRequest`?
- Director: Aprobar/rechazar (`OvertimeEntry`)?

¿O hay lógica más compleja que no veo?

---

### 3. CONTRATO DE EMPLEADO

**Mi pregunta:**
`EmploymentContract` tiene campos como `BaseSalary`, `PayFrequency`, `SalaryType`. 
¿Estos se pueden editar en runtime sin afectar el cálculo de nóminas anteriores?

**Preocupación:**
Si cambio el salario base, ¿las nóminas ya procesadas se recalculan? ¿O solo afecta las futuras?

**Necesito saber:**
- ¿Se usa `CreatedAt` fecha para determinar qué contrato aplica a cada período?
- ¿Hay un campo `EffectiveDate` o algo similar?
- ¿O simplemente siempre usa el último contrato?

---

### 4. BONOS MANUALES

**Mi pregunta:**
Para agregar un bono manual a una colilla sin cambiar BD:
¿Puedo simplemente crear un `PayslipEarning` con un `EarningType` de tipo "BONUS"?

**Lo que veo:**
```csharp
public class PayslipEarning
{
    public decimal Units { get; set; }      // 1
    public decimal Rate { get; set; }       // 10,000
    public decimal Amount { get; set; }     // 10,000
}
```

**Mi duda:**
¿Se recalcula automáticamente `GrossEarnings` en `Payslip` o debo hacerlo manualmente en código?

---

### 5. HORARIOS DE TRABAJO

**Mi pregunta:**
`WorkSchedule` existe en la BD pero dice que no se usa. ¿Para qué es exactamente?

**Necesito entender:**
- ¿Define las horas de trabajo diarias de un empleado?
- ¿Se usa en asistencia para validar si llegó a tiempo?
- ¿O es solo para registro informativo?

**Si no se usa para validación:**
¿Puedo simplemente hacer un CRUD frontal y listo?

---

## PREGUNTAS DE ARQUITECTURA

### 6. ALMACENAMIENTO DE CONFIGURACIÓN

**Mi pregunta:**
¿Hay alguna tabla o mecanismo para almacenar configuración de sistema sin tocar tablas existentes?

**Ejemplos:**
- ¿Tabla `SystemConfiguration` o `AppSettings`?
- ¿O debería usar un archivo de configuración (`appsettings.json`)?

---

### 7. VALIDACIÓN SIN BD

**Mi pregunta:**
Para validaciones de negocio (ej: un porcentaje no puede ser > 100%), ¿debo hacerlas:
- Solo en frontend (Blazor)?
- En backend en UseCase?
- En ambos?

---

### 8. COMPATIBILIDAD RETROACTIVA

**Mi pregunta:**
Si agrego nuevas funcionalidades sin modificar BD:
- ¿Los datos existentes seguirán siendo válidos?
- ¿Necesito migrar datos o adaptar lógica?

---

## RESPONDE ESTAS PREGUNTAS Y PODRÉ:

? Hacer un plan 100% viable sin modificar BD  
? Implementar deducciones porcentuales correctamente  
? Crear todas las páginas necesarias  
? Garantizar que todo funcione integrado  

---

## INFORMACIÓN QUE ME AYUDARÍA

Podrías confirmar/aclarar:

1. **¿Puedo crear TABLAS NUEVAS o está prohibido?**
   - ? Ni tablas nuevas (ni estructura)
   - ? Sí puedo crear tablas nuevas (solo no modificar existentes)

2. **¿El `DeductionType.Code` puede ser flexible?**
   - Ej: "DEDUCTION_5.5%" para porcentaje de 5.5%

3. **¿Las deducciones porcentuales son REALMENTE necesarias o es un "nice-to-have"?**
   - Las estatutarias ya funcionan hardcodeadas (CCSS)
   - ¿Necesitas que el usuario pueda crear deducciones porcentuales dinámicamente?

4. **¿El contrato de empleado se puede cambiar Y afectar solo nóminas futuras?**
   - Confirmación de lógica

5. **¿Los horarios de trabajo son CRÍTICOS o informativos?**
   - CRÍTICO: Afecta validación de asistencia
   - INFORMATIVO: Solo para registro

---

## ALTERNATIVA RÁPIDA

Si respondes estas 5 preguntas claves:
1. ¿Puedo crear tablas nuevas? (SI/NO)
2. ¿Deducciones % dinámicas son requeridas? (SI/NO)
3. ¿Horarios afectan asistencia? (SI/NO)
4. ¿Contrato se puede versionar? (SI/NO)
5. ¿Hay appsettings.json para config? (SI/NO)

En 30 minutos te doy un **PLAN IMPLEMENTACIÓN 100% VIABLE** listo para codificar. ??
