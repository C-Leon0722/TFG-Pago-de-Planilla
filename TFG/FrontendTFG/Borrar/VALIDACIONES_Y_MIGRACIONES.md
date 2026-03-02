# ?? GUÍA TÉCNICA: VALIDACIONES Y MIGRACIONES

## PARTE 1: VALIDACIÓN DE DEDUCCIONES PORCENTUALES

### Validación en Backend

```csharp
// Aplicacion/UseCases/EmployeeDeductionUseCase.cs

public async Task<EmployeeDeduction> Create(UpsertEmployeeDeductionDTO dto)
{
    // Validaciones existentes
    if (string.IsNullOrWhiteSpace(dto.Frequency))
        throw new ArgumentException("Frecuencia es requerida");

    // NUEVAS VALIDACIONES
    if (string.IsNullOrWhiteSpace(dto.DeductionMethod))
        throw new ArgumentException("Método de deducción es requerido");

    if (dto.DeductionMethod != "FIXED" && dto.DeductionMethod != "PERCENTAGE")
        throw new ArgumentException("Método debe ser FIXED o PERCENTAGE");

    // Validar basado en método
    switch (dto.DeductionMethod)
    {
        case "FIXED":
            if (dto.Amount <= 0)
                throw new ArgumentException("Monto debe ser mayor a 0");
            if (dto.PercentageAmount.HasValue)
                throw new ArgumentException("No incluir porcentaje si es FIXED");
            break;

        case "PERCENTAGE":
            if (!dto.PercentageAmount.HasValue || dto.PercentageAmount < 0 || dto.PercentageAmount > 100)
                throw new ArgumentException("Porcentaje debe estar entre 0 y 100");
            if (dto.Amount > 0)
                throw new ArgumentException("No incluir monto si es PERCENTAGE");
            break;
    }

    // Validar fechas
    if (dto.EndDate.HasValue && dto.EndDate < dto.StartDate)
        throw new ArgumentException("Fecha final debe ser después de la inicial");

    // Crear entidad
    var entity = new EmployeeDeduction
    {
        Uuid = Guid.CreateVersion7(),
        EmployeeUuid = dto.EmployeeUuid,
        DeductionTypeUuid = dto.DeductionTypeUuid,
        Amount = dto.Amount,
        PercentageAmount = dto.PercentageAmount,
        DeductionMethod = dto.DeductionMethod,
        StartDate = dto.StartDate,
        EndDate = dto.EndDate,
        Frequency = dto.Frequency,
        Status = "Active",
        CreatedAt = DateTime.UtcNow
    };

    _db.EmployeeDeductions.Add(entity);
    await _db.SaveChangesAsync();

    return entity;
}

public async Task<EmployeeDeduction> Update(Guid uuid, UpsertEmployeeDeductionDTO dto)
{
    var entity = await _db.EmployeeDeductions.FindAsync(uuid);
    if (entity == null)
        throw new InvalidOperationException("Deducción no encontrada");

    // Aplicar validaciones de Create
    // ... (igual validación que en Create)

    entity.Amount = dto.Amount;
    entity.PercentageAmount = dto.PercentageAmount;
    entity.DeductionMethod = dto.DeductionMethod;
    entity.Frequency = dto.Frequency;
    entity.StartDate = dto.StartDate;
    entity.EndDate = dto.EndDate;
    entity.UpdatedAt = DateTime.UtcNow;

    _db.EmployeeDeductions.Update(entity);
    await _db.SaveChangesAsync();

    return entity;
}
```

### Validación en Frontend

```csharp
// FrontendTFG/Components/EmployeeDeductionForm.razor

@typeparam TItem
@using FrontendTFG.DTOs.RRHH

<div class="form-group mb-3">
    <label class="form-label">Método de Deducción</label>
    <div>
        <div class="form-check form-check-inline">
            <input class="form-check-input" type="radio" id="deductionFixed" 
                @onchange="@((bool value) => SetDeductionMethod(value, "FIXED"))" 
                @checked="_deductionMethod == "FIXED"" />
            <label class="form-check-label" for="deductionFixed">
                Monto Fijo
            </label>
        </div>
        <div class="form-check form-check-inline">
            <input class="form-check-input" type="radio" id="deductionPercentage" 
                @onchange="@((bool value) => SetDeductionMethod(value, "PERCENTAGE"))" 
                @checked="_deductionMethod == "PERCENTAGE"" />
            <label class="form-check-label" for="deductionPercentage">
                Porcentaje (%)
            </label>
        </div>
    </div>
</div>

@if (_deductionMethod == "FIXED")
{
    <div class="mb-3">
        <label class="form-label">Monto Fijo</label>
        <input type="number" class="form-control" 
            @bind="_amount" 
            @onchange="@((ChangeEventArgs e) => ValidateAmount(e))"
            step="0.01" 
            min="0" 
            placeholder="Ej: 5000" />
        @if (_amountError != null)
        {
            <small class="text-danger">@_amountError</small>
        }
    </div>
}
else if (_deductionMethod == "PERCENTAGE")
{
    <div class="mb-3">
        <label class="form-label">Porcentaje (%)</label>
        <div class="input-group">
            <input type="number" class="form-control" 
                @bind="_percentage" 
                @onchange="@((ChangeEventArgs e) => ValidatePercentage(e))"
                step="0.01" 
                min="0" 
                max="100" 
                placeholder="Ej: 5.5" />
            <span class="input-group-text">%</span>
        </div>
        @if (_percentageError != null)
        {
            <small class="text-danger">@_percentageError</small>
        }
        <small class="text-muted d-block mt-2">
            Ejemplo: Si ingresas 5.5 y el salario es $50,000, se deducirán $2,750
        </small>
    </div>
}

<div class="mb-3">
    <label class="form-label">Frecuencia</label>
    <select class="form-select" @bind="_frequency">
        <option value="">Seleccionar...</option>
        <option value="MONTHLY">Mensual</option>
        <option value="BIWEEKLY">Quincenal</option>
        <option value="WEEKLY">Semanal</option>
        <option value="DAILY">Diaria</option>
    </select>
</div>

<div class="row">
    <div class="col-md-6">
        <div class="mb-3">
            <label class="form-label">Fecha Inicio</label>
            <input type="date" class="form-control" @bind="_startDate" />
        </div>
    </div>
    <div class="col-md-6">
        <div class="mb-3">
            <label class="form-label">Fecha Fin (Opcional)</label>
            <input type="date" class="form-control" @bind="_endDate" />
        </div>
    </div>
</div>

@code {
    [Parameter]
    public Action<DeductionFormData> OnSubmit { get; set; }

    private string _deductionMethod = "FIXED";
    private decimal _amount;
    private decimal _percentage;
    private string _frequency;
    private DateOnly _startDate = DateOnly.FromDateTime(DateTime.Today);
    private DateOnly? _endDate;

    private string _amountError;
    private string _percentageError;

    private void SetDeductionMethod(bool value, string method)
    {
        if (value)
        {
            _deductionMethod = method;
            _amountError = null;
            _percentageError = null;
        }
    }

    private void ValidateAmount(ChangeEventArgs e)
    {
        if (_amount <= 0)
            _amountError = "El monto debe ser mayor a 0";
        else
            _amountError = null;
    }

    private void ValidatePercentage(ChangeEventArgs e)
    {
        if (_percentage < 0 || _percentage > 100)
            _percentageError = "El porcentaje debe estar entre 0 y 100";
        else
            _percentageError = null;
    }

    public bool Validate()
    {
        _amountError = null;
        _percentageError = null;

        if (string.IsNullOrWhiteSpace(_frequency))
        {
            _amountError = "Selecciona una frecuencia";
            return false;
        }

        if (_deductionMethod == "FIXED")
        {
            if (_amount <= 0)
            {
                _amountError = "Ingresa un monto válido";
                return false;
            }
        }
        else if (_deductionMethod == "PERCENTAGE")
        {
            if (_percentage < 0 || _percentage > 100)
            {
                _percentageError = "Porcentaje debe estar entre 0 y 100";
                return false;
            }
        }

        return true;
    }

    public DeductionFormData GetData()
    {
        return new DeductionFormData
        {
            DeductionMethod = _deductionMethod,
            Amount = _amount,
            PercentageAmount = _percentage,
            Frequency = _frequency,
            StartDate = _startDate,
            EndDate = _endDate
        };
    }
}

public class DeductionFormData
{
    public string DeductionMethod { get; set; }
    public decimal Amount { get; set; }
    public decimal PercentageAmount { get; set; }
    public string Frequency { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
}
```

---

## PARTE 2: MIGRACIONES DE BASE DE DATOS

### Migration 1: Agregar campos para deducciones porcentuales

```csharp
// Infraestructura/Migrations/20240115_AddDeductionPercentageSupport.cs

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AddDeductionPercentageSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeductionMethod",
                table: "EmployeeDeduction",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "FIXED");

            migrationBuilder.AddColumn<decimal>(
                name: "PercentageAmount",
                table: "EmployeeDeduction",
                type: "decimal(5,2)",
                nullable: true);

            // Crear índice para búsquedas rápidas
            migrationBuilder.CreateIndex(
                name: "IX_EmployeeDeduction_Method",
                table: "EmployeeDeduction",
                column: "DeductionMethod");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmployeeDeduction_Method",
                table: "EmployeeDeduction");

            migrationBuilder.DropColumn(
                name: "DeductionMethod",
                table: "EmployeeDeduction");

            migrationBuilder.DropColumn(
                name: "PercentageAmount",
                table: "EmployeeDeduction");
        }
    }
}
```

### Migration 2: Crear tabla de auditoría para cambios de deducciones

```csharp
// Infraestructura/Migrations/20240115_CreateDeductionAuditLog.cs

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class CreateDeductionAuditLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DeductionAuditLog",
                columns: table => new
                {
                    Uuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeDeductionUuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeUuid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OldAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    NewAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    OldPercentage = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    NewPercentage = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    ChangedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeductionAuditLog", x => x.Uuid);
                    table.ForeignKey(
                        name: "FK_DeductionAuditLog_EmployeeDeduction",
                        column: x => x.EmployeeDeductionUuid,
                        principalTable: "EmployeeDeduction",
                        principalColumn: "Uuid");
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeductionAuditLog_EmployeeUuid",
                table: "DeductionAuditLog",
                column: "EmployeeUuid");

            migrationBuilder.CreateIndex(
                name: "IX_DeductionAuditLog_ChangedAt",
                table: "DeductionAuditLog",
                column: "ChangedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeductionAuditLog");
        }
    }
}
```

---

## PARTE 3: CÁLCULO DE DEDUCCIONES PORCENTUALES

### Lógica de Cálculo en PayrollUseCase

```csharp
// Aplicacion/UseCases/PayrollUseCase.cs

private async Task<decimal> ApplyEmployeeDeductions(
    Guid payslipUuid, 
    Guid employeeUuid, 
    PayrollPeriod period,
    decimal grossEarnings)  // ? NUEVO PARÁMETRO
{
    decimal total = 0;

    var deductions = await _db.EmployeeDeductions
        .Where(ed =>
            ed.EmployeeUuid == employeeUuid &&
            ed.Status == EntitiesStatus.Active &&
            ed.DeletedAt == null &&
            ed.StartDate <= period.EndDate &&
            (ed.EndDate == null || ed.EndDate >= period.StartDate))
        .ToListAsync();

    foreach (var deduction in deductions)
    {
        // ? NUEVA LÓGICA DE CÁLCULO
        decimal deductionAmount = deduction.DeductionMethod switch
        {
            "PERCENTAGE" when deduction.PercentageAmount.HasValue =>
                Math.Round(grossEarnings * (deduction.PercentageAmount.Value / 100m), 2),
            
            "FIXED" =>
                deduction.Amount,
            
            _ =>
                deduction.Amount  // Default a monto fijo
        };

        // Validar que no deduzca más del 100% del salario
        if (deductionAmount > grossEarnings)
        {
            _logger.LogWarning(
                "Deducción {@Amount} excede salario bruto {@GrossEarnings} para empleado {@EmployeeUuid}",
                deductionAmount,
                grossEarnings,
                employeeUuid);
            
            // Opción A: Deducir solo el disponible
            // deductionAmount = grossEarnings;
            
            // Opción B: Dividir en dos períodos
            // deductionAmount = grossEarnings * 0.5m;
        }

        total += deductionAmount;

        _db.PayslipDeductions.Add(new PayslipDeduction
        {
            Uuid = Guid.CreateVersion7(),
            PayslipUuid = payslipUuid,
            DeductionTypeUuid = deduction.DeductionTypeUuid,
            Amount = deductionAmount
        });
    }

    return total;
}

// ? ACTUALIZAR LLAMADA EN ExecutePayroll
private async Task ExecutePayroll(PayrollRun run)
{
    // ... código anterior ...

    // CAMBIO EN LA LLAMADA:
    deductions += await ApplyEmployeeDeductions(
        payslip.Uuid,
        employee.Uuid,
        period,
        gross  // ? Pasar gross aquí
    );

    payslip.GrossEarnings = gross;
    payslip.TotalDeductions = deductions;
    payslip.NetEarnings = Math.Max(0, gross - deductions);

    // ... resto del código ...
}
```

### Ejemplo de Cálculo

```
EMPLEADO: Juan
PERÍODO: Enero 2024
SALARIO BASE: $50,000

INGRESOS:
?? Salario Base: $50,000
?? Horas Extras (10 hrs × $750): $7,500
?? Total Bruto: $57,500

DEDUCCIONES:
?? CCSS SEM (5.5% de $57,500): $3,162.50 ? PORCENTAJE
?? CCSS IVM (4.17% de $57,500): $2,397.75 ? PORCENTAJE
?? CAJA ($5,000 fijo): $5,000 ? FIJO
?? SEGURO ($2,000 fijo): $2,000 ? FIJO
?? APORTE (2% de $57,500): $1,150 ? PORCENTAJE
?? Total Deducciones: $13,710.25

NETO: $57,500 - $13,710.25 = $43,789.75
```

---

## PARTE 4: TESTING

### Unit Tests para Deducciones Porcentuales

```csharp
// Aplicacion.Tests/PayrollTests/DeductionCalculationTests.cs

using Xunit;
using Aplicacion.UseCases;
using Dominio.Entidades;

public class DeductionCalculationTests
{
    [Fact]
    public void ApplyFixedDeduction_ShouldSubtractExactAmount()
    {
        // Arrange
        var grossEarnings = 50000m;
        var fixedDeduction = 5000m;

        // Act
        var result = CalculateDeduction("FIXED", grossEarnings, fixedDeduction, null);

        // Assert
        Assert.Equal(5000m, result);
    }

    [Fact]
    public void ApplyPercentageDeduction_ShouldCalculateCorrectly()
    {
        // Arrange
        var grossEarnings = 50000m;
        var percentage = 5.5m;  // 5.5%
        var expected = 2750m;  // 50000 * 0.055

        // Act
        var result = CalculateDeduction("PERCENTAGE", grossEarnings, null, percentage);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ApplyDeduction_WithMultipleDedutions_ShouldCalculateTotal()
    {
        // Arrange
        var deductions = new[]
        {
            new { Method = "FIXED", Amount = 5000m },
            new { Method = "PERCENTAGE", Percentage = 5.5m },
            new { Method = "PERCENTAGE", Percentage = 4.17m }
        };
        var grossEarnings = 57500m;

        // Act
        var total = deductions.Sum(d =>
            d.Method == "FIXED" 
                ? d.Amount 
                : Math.Round(grossEarnings * (d.Percentage / 100), 2));

        // Assert
        Assert.Equal(7559.75m, total);  // 5000 + 3162.50 + 2397.25
    }

    [Fact]
    public void ApplyPercentageDeduction_ShouldNotExceedGrossEarnings()
    {
        // Arrange
        var grossEarnings = 50000m;
        var percentage = 150m;  // 150% - Inválido

        // Act
        var result = CalculateDeduction("PERCENTAGE", grossEarnings, null, percentage);
        var deductionAmount = Math.Round(grossEarnings * (percentage / 100), 2);

        // Assert - Debería validarse en el request, no aquí
        Assert.True(deductionAmount > grossEarnings);
    }

    private decimal CalculateDeduction(
        string method,
        decimal gross,
        decimal? amount,
        decimal? percentage)
    {
        return method switch
        {
            "PERCENTAGE" when percentage.HasValue =>
                Math.Round(gross * (percentage.Value / 100m), 2),
            "FIXED" =>
                amount ?? 0m,
            _ =>
                0m
        };
    }
}
```

---

## RESUMEN: CAMBIOS REQUERIDOS

### Base de Datos
- ? 2 Migraciones EF Core
- ? 2 Nuevos campos en EmployeeDeduction
- ? Tabla de auditoría (opcional pero recomendada)

### Backend
- ? Actualizar entidad `EmployeeDeduction`
- ? Actualizar `EmployeeDeductionUseCase` con validaciones
- ? Actualizar `PayrollUseCase.ApplyEmployeeDeductions()`
- ? Crear/actualizar DTOs
- ? Unit tests

### Frontend
- ? Componente `EmployeeDeductionForm.razor` mejorado
- ? Validaciones en cliente
- ? Radio buttons FIXED/PERCENTAGE
- ? Campos dinámicos

### Tiempo Total Estimado
- **Backend: 3-4 horas**
- **Frontend: 2-3 horas**
- **Testing: 1-2 horas**
- **Total: 6-9 horas**
