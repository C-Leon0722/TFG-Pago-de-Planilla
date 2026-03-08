# ✅ PORCENTAJES EN DEDUCCIONES - IMPLEMENTADO

## 🎯 Cambios Realizados

### 1️⃣ DTOs Actualizados

#### **Backend**: `Aplicacion/DTOs/Payrolls/PayslipDetailDTO.cs`
```csharp
public class PayslipDeductionItemDTO
{
    public string TypeName { get; set; } = string.Empty;
    public string TypeCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal? PercentageRate { get; set; }  // ⬅️ NUEVO
}
```

#### **Frontend**: `FrontendTFG/DTOs/Payslips/PayslipDetailDTO.cs`
```csharp
public class PayslipDeductionItemDTO
{
    public string TypeName { get; set; } = string.Empty;
    public string TypeCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal? PercentageRate { get; set; }  // ⬅️ NUEVO
}
```

### 2️⃣ Backend - Cálculo Automático del Porcentaje

#### **Nuevo Método Helper** en `PayslipUseCase.cs`:
```csharp
private static decimal? ExtractPercentageFromCode(string? deductionCode)
{
    if (TryGetPercentageRateFromCode(deductionCode, out var percentage))
    {
        return percentage;
    }
    return null;
}
```

#### **Aplicado en ambos métodos**:
- ✅ `GetMineDetail()` - Para empleados
- ✅ `GetDetailForAdmin()` - Para RRHH/Admin

```csharp
Deductions = p.PayslipDeductions.Select(d => new PayslipDeductionItemDTO
{
    TypeName = d.DeductionTypeUu.Name,
    TypeCode = d.DeductionTypeUu.Code,
    Amount = d.Amount,
    PercentageRate = ExtractPercentageFromCode(d.DeductionTypeUu.Code)  // ⬅️ NUEVO
}).ToList()
```

### 3️⃣ PDF - Muestra el Porcentaje

#### **Actualizado** `ApiBackend/Endpoints/PayslipEndpoints.cs`:
```csharp
foreach (var deduction in detail.Deductions)
{
    var conceptText = deduction.TypeName;
    if (deduction.PercentageRate.HasValue)
    {
        conceptText = $"{deduction.TypeName} ({deduction.PercentageRate:0.##}%)";
    }
    
    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2)
        .Padding(4).Text(conceptText);
    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2)
        .Padding(4).AlignRight().Text(Money(deduction.Amount, culture));
}
```

#### **Resultado en PDF**:
```
Deducciones
────────────────────────────────────
Concepto                        Monto
────────────────────────────────────
CCSS + Banco Popular          ₡48,350
Renta                         ₡12,500
Préstamo Voluntario (10%)     ₡50,000
Pensión Voluntaria (5%)       ₡25,000
────────────────────────────────────
Total Deducciones             ₡135,850
```

### 4️⃣ Frontend - Badge Visual del Porcentaje

#### **Actualizado** `FrontendTFG/Pages/Employee/MisColillas.razor`:
```razor
@foreach (var item in _selectedDetail.Deductions)
{
    <tr>
        <td>
            @item.TypeName
            @if (item.PercentageRate.HasValue)
            {
                <span class="badge bg-warning text-dark ms-1">
                    @item.PercentageRate.Value.ToString("0.##")%
                </span>
            }
            @if (!string.IsNullOrWhiteSpace(item.TypeCode))
            {
                <br/><small class="text-muted">(@item.TypeCode)</small>
            }
        </td>
        <td class="text-end fw-semibold">
            @CurrencyFormatter.Format(item.Amount)
        </td>
    </tr>
}
```

#### **Resultado Visual en Modal**:
```
┌─────────────────────────────────────────────────────┐
│ Deducciones                                         │
├─────────────────────────────────────────────────────┤
│ Concepto                              Monto         │
├─────────────────────────────────────────────────────┤
│ CCSS + Banco Popular                  ₡ 48,350     │
│ Renta                                 ₡ 12,500     │
│ Préstamo Voluntario [10%]             ₡ 50,000     │
│   (PRESTAMO_VOL_10%)                                │
│ Pensión Voluntaria [5%]               ₡ 25,000     │
│   (PENSION_VOL_5%)                                  │
├─────────────────────────────────────────────────────┤
│ Total Deducciones                     ₡ 135,850    │
└─────────────────────────────────────────────────────┘

[Badge amarillo = porcentaje]
```

## 📋 Cómo Detecta el Porcentaje

El sistema reconoce deducciones porcentuales si el **código** tiene alguno de estos formatos:

### **Formato 1**: Termina con `%`
```
PRESTAMO_10%        → 10%
AHORRO_5%           → 5%
PENSION-VOL-15%     → 15%
```

### **Formato 2**: Empieza con `PCT_`
```
PCT_10              → 10%
PCT_5.5             → 5.5%
PCT_12              → 12%
```

### **Formato 3**: Empieza con `PERCENT_`
```
PERCENT_10          → 10%
PERCENT_8.5         → 8.5%
PERCENT_15          → 15%
```

## ✅ Beneficios

✅ **Transparencia**: Empleados ven claramente qué deducciones son porcentuales  
✅ **Automático**: No requiere configuración adicional, se detecta del código  
✅ **Consistente**: Mismo formato en modal web y PDF descargable  
✅ **Flexible**: Soporta decimales (ej: 5.5%, 10.25%)  

## 📊 Ejemplo Completo

### **Crear Deducción Porcentual**:
```http
POST /api/deduction-types
{
  "code": "PRESTAMO_VOL_10%",
  "name": "Préstamo Voluntario",
  "scope": "EMPLOYEE"
}
```

### **Asignar a Empleado**:
```http
POST /api/employee-deductions
{
  "employeeUuid": "...",
  "deductionTypeUuid": "...",
  "amount": 0,  // No se usa, se calcula automáticamente
  "startDate": "2025-01-01"
}
```

### **Resultado Automático**:
- ✅ En la planilla: `Salario Bruto × 10% = Monto de Deducción`
- ✅ En el modal web: Badge `10%`
- ✅ En el PDF: `"Préstamo Voluntario (10%)"`

## 🎯 Archivos Modificados

### Backend:
1. ✅ `Aplicacion/DTOs/Payrolls/PayslipDetailDTO.cs`
2. ✅ `Aplicacion/UseCases/PayslipUseCase.cs`
3. ✅ `ApiBackend/Endpoints/PayslipEndpoints.cs`

### Frontend:
1. ✅ `FrontendTFG/DTOs/Payslips/PayslipDetailDTO.cs`
2. ✅ `FrontendTFG/Pages/Employee/MisColillas.razor`

---

**Estado**: ✅ Implementación completa  
**Compilación**: ✅ Exitosa  
**Pendiente**: Integrar vista de colillas en página de Nómina para RRHH/Admin
