# ?? ANÁLISIS COMPLETO Y PLAN DE IMPLEMENTACIÓN POR FASES

## PARTE 1: ANÁLISIS DE DEDUCCIONES PORCENTUALES

### ?? PROBLEMA IDENTIFICADO: Deducciones NO están implementadas como porcentuales

#### Situación Actual:
```csharp
// En PayrollUseCase.cs - ApplyEmployeeDeductions()
foreach (var deduction in deductions)
{
    total += deduction.Amount;  // ? Se suma MONTO FIJO
    
    _db.PayslipDeductions.Add(new PayslipDeduction
    {
        Amount = deduction.Amount  // ? MONTO FIJO, NO PORCENTAJE
    });
}
```

#### El Problema:
1. **EmployeeDeduction.Amount** es un `decimal` que solo guarda montos FIJOS
2. NO hay campo `PercentageAmount` o tipo de deducción que indique si es porcentaje
3. Las deducciones se aplican siempre como monto fijo, nunca como porcentaje
4. Las deducciones estatutarias (CCSS) SÍ son porcentuales pero hardcodeadas

#### Deducciones Estatutarias (Que SÍ son porcentuales):
```csharp
private static readonly Dictionary<string, decimal> StatutoryRates = new()
{
    { "CCSS_SEM", 0.055m },   // 5.5% - Seguro Enfermedad y Maternidad ?
    { "CCSS_IVM", 0.0417m }   // 4.17% - Invalidez, Vejez y Muerte ?
};
```

#### Deducciones del Empleado (Que NO son porcentuales):
```csharp
// EmployeeDeduction - Solo permite montos fijos
public decimal Amount { get; set; }  // ? Solo número, no hay porcentaje
```

---

## PARTE 2: SOLUCIÓN RECOMENDADA PARA DEDUCCIONES PORCENTUALES

### Opción A: Extender EmployeeDeduction (RECOMENDADO)

**Agregar campos a `EmployeeDeduction`:**

```csharp
public partial class EmployeeDeduction
{
    public Guid Uuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public Guid DeductionTypeUuid { get; set; }
    
    // ACTUAL (Solo monto fijo)
    public decimal Amount { get; set; }
    
    // NUEVO (Deducción porcentual)
    public decimal? PercentageAmount { get; set; }  // Ej: 5.5 = 5.5%
    public string DeductionMethod { get; set; }     // "FIXED" o "PERCENTAGE"
    
    // Datos existentes
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Frequency { get; set; }
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
    // ...
}
```

**Migración de BD requerida:**
```sql
-- Agregar columnas
ALTER TABLE EmployeeDeduction
ADD DeductionMethod NVARCHAR(20) DEFAULT 'FIXED',
    PercentageAmount DECIMAL(5, 2) NULL;

-- Actualizar registros existentes
UPDATE EmployeeDeduction SET DeductionMethod = 'FIXED' WHERE Amount > 0;
```

**Actualizar PayrollUseCase:**
```csharp
private async Task<decimal> ApplyEmployeeDeductions(
    Guid payslipUuid, 
    Guid employeeUuid, 
    PayrollPeriod period,
    decimal grossEarnings)  // ?? Agregar parámetro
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
        // ?? LÓGICA DE CÁLCULO MEJORADA
        decimal deductionAmount = deduction.DeductionMethod switch
        {
            "PERCENTAGE" => Math.Round(grossEarnings * (deduction.PercentageAmount.Value / 100), 2),
            "FIXED" => deduction.Amount,
            _ => deduction.Amount
        };

        total += deductionAmount;

        _db.PayslipDeductions.Add(new PayslipDeduction
        {
            Uuid = Guid.CreateVersion7(),
            PayslipUuid = payslipUuid,
            DeductionTypeUuid = deduction.DeductionTypeUuid,
            Amount = deductionAmount  // ? Ahora es correcto
        });
    }

    return total;
}

// ?? En ExecutePayroll(), actualizar la llamada:
deductions += await ApplyEmployeeDeductions(
    payslip.Uuid,
    employee.Uuid,
    period,
    gross  // ? Pasar ingresos brutos
);
```

---

### Opción B: Crear tabla separada `EmployeeDeductionPercentage`

```csharp
public partial class EmployeeDeductionPercentage
{
    public Guid Uuid { get; set; }
    public Guid EmployeeUuid { get; set; }
    public Guid DeductionTypeUuid { get; set; }
    
    public decimal Percentage { get; set; }  // 5.5, 10, etc.
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Frequency { get; set; }
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

**RECOMENDACIÓN:** La **Opción A** es mejor porque:
- ? Una sola tabla
- ? Compatible con deducciones fijas
- ? Menos complejidad
- ? Migración más simple

---

## PARTE 3: AUDITORÍA DE USO DE TABLAS

### ? TABLAS COMPLETAMENTE UTILIZADAS

| Tabla | Backend | Frontend | Estado |
|-------|---------|----------|--------|
| Account | ? Auth | ? Seguridad | Completo |
| Person | ? CRUD | ? Empleados | Completo |
| Employee | ? CRUD | ? Empleados | Completo |
| Department | ? CRUD | ? Mantenimientos | Completo |
| JobPosition | ? CRUD | ? Mantenimientos | Completo |
| Role | ? CRUD | ? Seguridad | Completo |
| LeaveType | ? CRUD | ? Mantenimientos | Completo |
| LeaveRequest | ? CRUD | ? Solicitudes/Aprobaciones | Completo |
| Attendance | ? CRUD | ? Asistencia | Completo |
| DeductionType | ? CRUD | ? Mantenimientos | Completo |
| EmployeeDeduction | ? CRUD | ? Empleados | Completo (pero sin % ) |
| EarningType | ? CRUD | ? Mantenimientos | Completo |
| BonusRecord | ? CRUD | ? Aguinaldo | Completo |
| PayrollCalendar | ? CRUD | ? Nómina | Completo |
| PayrollPeriod | ? CRUD | ? Nómina | Completo |
| PayrollRun | ? Exec | ? Nómina | Completo |
| Payslip | ? CRUD | ? Colillas | Completo |
| PayslipEarning | ? Auto | ? Colillas | Completo |
| PayslipDeduction | ? Auto | ? Colillas | Completo |
| Holiday | ? CRUD | ? Mantenimientos | Completo |
| Termination | ? CRUD | ? Liquidación | Completo |
| Notification | ? CRUD | ? Notificaciones | Completo |

### ?? TABLAS PARCIALMENTE UTILIZADAS

| Tabla | Problema | Impacto | Solución |
|-------|----------|--------|----------|
| **EmploymentContract** | CRUD en endpoint pero NO en frontend | ALTO | Crear CRUD UI |
| **WorkSchedule** | Endpoints existen pero NO se usan | ALTO | Crear CRUD UI + validación |
| **OvertimeRequest/Entry** | Endpoints ? pero NO hay página | ALTO | Crear página de gestión |
| **LeaveAttachment** | Se crea automático, gestión manual NO | BAJO | Agregar descarga |
| **AccountToken** | Backend only (transparente) | NINGUNO | N/A |
| **AccountCredential** | Backend only (encriptado) | NINGUNO | N/A |

### ? TABLAS NO UTILIZADAS

| Tabla | Por qué | Recomendación |
|-------|--------|---------------|
| **Company** | Multi-empresa NO implementada | Documentar como futura expansión |
| **DeductionType.Description** | Campo existe pero NO se usa | Rellenar en datos maestros |

---

## PARTE 4: DETALLE DE LO QUE FALTA IMPLEMENTAR

### 1. DEDUCCIONES PORCENTUALES ?? CRÍTICO

**Estado Actual:**
- Solo deducciones fijas
- Las estatutarias (CCSS) son hardcodeadas
- No hay UI para deducciones porcentuales

**Cambios Requeridos:**
- Migración de BD: Agregar campos `DeductionMethod` y `PercentageAmount`
- Actualizar `PayrollUseCase.ApplyEmployeeDeductions()`
- Actualizar UI de `EmployeeDeductionEndpoints` para aceptar porcentajes
- Crear DTO con campo `DeductionMethod`
- Actualizar Frontend para elegir FIXED o PERCENTAGE

**Impacto:** ALTO - Las deducciones son críticas  
**Tiempo:** 4-6 horas

---

### 2. HORAS EXTRAS ?? CRÍTICO

**Estado Actual:**
- Tabla `OvertimeRequest` existe
- Tabla `OvertimeEntry` existe
- Endpoints implementados en `OvertimeEndpoints.cs`
- NO hay página en frontend

**Cambios Requeridos:**
- Crear página `/horas-extras` en Blazor
- Lista de solicitudes (Colaborador)
- Nueva solicitud (Modal)
- Aprobación/Rechazo (Director)
- Cálculo automático en nómina ? (ya funciona)

**Impacto:** ALTO - Feature completo pero sin UI  
**Tiempo:** 3-4 horas

---

### 3. BONOS MANUALES ?? IMPORTANTE

**Estado Actual:**
- Tabla `PayslipEarning` existe
- Se puede crear manualmente en BD
- NO hay UI para agregar en nómina

**Cambios Requeridos:**
- Modal "Agregar Earning" en página `/nomina`
- Seleccionar tipo (BONUS, COMMISSION, etc.)
- Ingresar monto
- Recalcular colilla

**Impacto:** MEDIO - Feature bonus  
**Tiempo:** 2-3 horas

---

### 4. CONTRATO DE EMPLEADO ?? IMPORTANTE

**Estado Actual:**
- Tabla `EmploymentContract` existe
- Endpoints CRUD implementados
- Se crea automático al crear empleado
- NO hay page para modificar después

**Cambios Requeridos:**
- Crear CRUD para `EmploymentContract`
- Página `/empleados/{uuid}/contrato`
- Editar salario base
- Cambiar horario de trabajo
- Historial de cambios

**Impacto:** MEDIO - Modificación de salarios  
**Tiempo:** 3-4 horas

---

### 5. HORARIOS DE TRABAJO ?? IMPORTANTE

**Estado Actual:**
- Tabla `WorkSchedule` existe
- Endpoints CRUD implementados
- Se vincula a EmploymentContract
- NO hay page para crear/editar

**Cambios Requeridos:**
- Crear página `/horarios`
- CRUD de horarios
- Asignar a empleados
- Validación en asistencia (opcional)
- Reportes de horas

**Impacto:** BAJO - Pero afecta asistencia  
**Tiempo:** 3-4 horas

---

## PARTE 5: PLAN DE IMPLEMENTACIÓN POR FASES

### ?? FASE 0: PREPARACIÓN (1-2 días)

**Objetivo:** Tener todo documentado y listo

**Tareas:**
1. ? Crear migraciones EF Core para EmployeeDeduction
2. ? Documentar cambios de esquema
3. ? Crear DTOs con nuevos campos
4. ? Unit tests para lógica de cálculo

**Entregables:**
- Migration folder actualizado
- DTOs nuevos
- Plan de rollback

**Responsable:** DevOps/Backend  
**Duración:** 1-2 días

---

### ?? FASE 1: DEDUCCIONES PORCENTUALES (CRÍTICO) (4-6 días)

**Semanas: 1-2**

**Sprint 1: Backend Deducciones Porcentuales**

**Tareas:**
1. Ejecutar migración de BD
2. Actualizar entidades:
   - `EmployeeDeduction`: Agregar `DeductionMethod`, `PercentageAmount`
   - `DeductionType`: Agregar campo opcional `DefaultPercentage`
3. Actualizar `PayrollUseCase.ApplyEmployeeDeductions()`
4. Actualizar DTOs:
   - `UpsertEmployeeDeductionDTO`: Agregar `DeductionMethod`, `PercentageAmount`
5. Actualizar `EmployeeDeductionUseCase`:
   - Validar que porcentaje esté entre 0-100
   - Lógica para calcular monto o porcentaje
6. Tests unitarios

**Código a implementar:**

```csharp
// Aplicacion/DTOs/Employee/UpsertEmployeeDeductionDTO.cs
public class UpsertEmployeeDeductionDTO
{
    public Guid DeductionTypeUuid { get; set; }
    public decimal Amount { get; set; }  // Para FIXED
    public decimal? PercentageAmount { get; set; }  // Para PERCENTAGE
    public string DeductionMethod { get; set; }  // "FIXED" o "PERCENTAGE"
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Frequency { get; set; }  // MONTHLY, BIWEEKLY, etc.
}

// Validación en EmployeeDeductionUseCase
if (dto.DeductionMethod == "PERCENTAGE")
{
    if (dto.PercentageAmount < 0 || dto.PercentageAmount > 100)
        throw new ArgumentException("Porcentaje debe estar entre 0 y 100");
}
if (dto.DeductionMethod == "FIXED")
{
    if (dto.Amount < 0)
        throw new ArgumentException("Monto no puede ser negativo");
}
```

**Entregables:**
- BD con nuevos campos
- Lógica de cálculo funcionando
- Tests pasando

**Responsable:** Backend  
**Duración:** 3-4 días

---

**Sprint 2: Frontend Deducciones Porcentuales**

**Tareas:**
1. Actualizar DTOs en Frontend
2. Actualizar componente de asignación de deducciones
3. Radio buttons: FIXED / PERCENTAGE
4. Validación en cliente
5. Actualizar endpoint call

**Código a implementar:**

```razor
<!-- En /empleados o modal de deducción -->
<div class="form-check">
    <input class="form-check-input" type="radio" id="deductionFixed" 
        @onchange="@((bool value) => SetDeductionMethod(value, 'FIXED'))" 
        @checked="_deductionMethod == 'FIXED'" />
    <label class="form-check-label">Monto Fijo</label>
</div>

<div class="form-check">
    <input class="form-check-input" type="radio" id="deductionPercentage" 
        @onchange="@((bool value) => SetDeductionMethod(value, 'PERCENTAGE'))" 
        @checked="_deductionMethod == 'PERCENTAGE'" />
    <label class="form-check-label">Porcentaje (%)</label>
</div>

@if (_deductionMethod == "FIXED")
{
    <div class="mb-3">
        <label class="form-label">Monto Fijo</label>
        <input type="number" class="form-control" @bind="_amount" step="0.01" />
    </div>
}
else if (_deductionMethod == "PERCENTAGE")
{
    <div class="mb-3">
        <label class="form-label">Porcentaje (%)</label>
        <input type="number" class="form-control" @bind="_percentage" 
            step="0.01" min="0" max="100" />
    </div>
}
```

**Entregables:**
- UI actualizada
- Validaciones en cliente
- Funcionamiento end-to-end

**Responsable:** Frontend  
**Duración:** 2-3 días

---

### ?? FASE 2: HORAS EXTRAS (CRÍTICO) (3-4 días)

**Semanas: 2-3**

**Sprint 1: Página de Horas Extras (Backend)**

**Tareas:**
1. Verificar endpoints en `OvertimeEndpoints.cs` ?
2. Revisar DTOs:
   - `RequestOvertimeDTO`
   - `OvertimeRequestDTO`
   - `OvertimeEntryDTO`
3. Verificar lógica en `OvertimeUseCase`
4. Tests

**Entregables:**
- Endpoints validados
- DTOs completos
- Tests de API

**Responsable:** Backend  
**Duración:** 1 día

---

**Sprint 2: Frontend - Página de Horas Extras**

**Tareas:**
1. Crear `/horas-extras.razor`
2. Lista de mis solicitudes (Colaborador)
3. Modal nueva solicitud
4. Tabla de pendientes (Director)
5. Botones aprobar/rechazar (Director)

**Estructura de componente:**

```razor
@page "/horas-extras"
@attribute [Authorize(Roles = "Colaborador,Director,RRHH")]
@using FrontendTFG.DTOs.RRHH
@inject ApiService ApiService
@inject IToastService ToastService

<h1>Gestión de Horas Extras</h1>

@if (IsColaborador)
{
    <button class="btn btn-primary" @onclick="OpenNewRequestModal">
        ? Nueva Solicitud
    </button>
    
    <div class="table-responsive">
        <table class="table">
            <thead>
                <tr>
                    <th>Fecha</th>
                    <th>Horas</th>
                    <th>Razón</th>
                    <th>Estado</th>
                    <th>Acciones</th>
                </tr>
            </thead>
            <tbody>
                @foreach (var request in _myRequests)
                {
                    <tr>
                        <td>@request.RequestDate.ToShortDateString()</td>
                        <td>@request.HoursRequested</td>
                        <td>@request.Reason</td>
                        <td>
                            <span class="badge @GetStatusBadge(request.Status)">
                                @request.Status
                            </span>
                        </td>
                        <td>
                            @if (request.Status == "PENDING")
                            {
                                <button class="btn btn-sm btn-danger" 
                                    @onclick="@(() => DeleteRequestAsync(request))">
                                    Cancelar
                                </button>
                            }
                        </td>
                    </tr>
                }
            </tbody>
        </table>
    </div>
}

@if (IsDirector)
{
    <h3>Solicitudes Pendientes de Aprobación</h3>
    <div class="table-responsive">
        <table class="table">
            <thead>
                <tr>
                    <th>Empleado</th>
                    <th>Fecha</th>
                    <th>Horas</th>
                    <th>Razón</th>
                    <th>Acciones</th>
                </tr>
            </thead>
            <tbody>
                @foreach (var request in _pendingRequests)
                {
                    <tr>
                        <td>@request.EmployeeName</td>
                        <td>@request.RequestDate.ToShortDateString()</td>
                        <td>@request.HoursRequested</td>
                        <td>@request.Reason</td>
                        <td>
                            <button class="btn btn-sm btn-success" 
                                @onclick="@(() => ApproveAsync(request))">
                                ? Aprobar
                            </button>
                            <button class="btn btn-sm btn-danger" 
                                @onclick="@(() => RejectAsync(request))">
                                ? Rechazar
                            </button>
                        </td>
                    </tr>
                }
            </tbody>
        </table>
    </div>
}

<!-- Modal Nueva Solicitud -->
@if (_showNewRequestModal)
{
    <div class="modal fade show d-block" style="background: rgba(0,0,0,0.4);">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title">Nueva Solicitud de Horas Extras</h5>
                    <button type="button" class="btn-close" @onclick="CloseNewRequestModal"></button>
                </div>
                <div class="modal-body">
                    <div class="mb-3">
                        <label class="form-label">Fecha</label>
                        <input type="date" class="form-control" @bind="_requestDate" />
                    </div>
                    <div class="mb-3">
                        <label class="form-label">Horas a Trabajar</label>
                        <input type="number" class="form-control" @bind="_requestHours" 
                            step="0.5" min="0.5" max="12" />
                    </div>
                    <div class="mb-3">
                        <label class="form-label">Razón</label>
                        <textarea class="form-control" @bind="_requestReason" rows="3"></textarea>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-secondary" @onclick="CloseNewRequestModal">
                        Cancelar
                    </button>
                    <button type="button" class="btn btn-primary" @onclick="SubmitRequestAsync">
                        Solicitar
                    </button>
                </div>
            </div>
        </div>
    </div>
}

@code {
    private bool _showNewRequestModal;
    private List<OvertimeRequestDTO> _myRequests = new();
    private List<OvertimeRequestDTO> _pendingRequests = new();
    
    private DateOnly _requestDate;
    private decimal _requestHours;
    private string _requestReason = "";
    
    private bool IsColaborador => /* check role */;
    private bool IsDirector => /* check role */;

    protected override async Task OnInitializedAsync()
    {
        await LoadRequestsAsync();
    }

    private async Task LoadRequestsAsync()
    {
        var result = await ApiService.GetApiDataAsync<List<OvertimeRequestDTO>>(
            "api/overtime-requests/");
        if (result.IsSuccess && result.Data is not null)
        {
            _myRequests = result.Data
                .Where(r => r.Status != "APPROVED" && r.Status != "REJECTED")
                .ToList();
            _pendingRequests = result.Data
                .Where(r => r.Status == "PENDING")
                .ToList();
        }
    }

    private void OpenNewRequestModal() => _showNewRequestModal = true;
    private void CloseNewRequestModal() => _showNewRequestModal = false;

    private async Task SubmitRequestAsync()
    {
        var dto = new
        {
            WorkDate = _requestDate,
            HoursRequested = _requestHours,
            Reason = _requestReason
        };

        var result = await ApiService.PostApiDataAsync<OvertimeRequestDTO>(
            "api/overtime-requests/", dto);

        if (result.IsSuccess)
        {
            ToastService.Success("Solicitud creada");
            CloseNewRequestModal();
            await LoadRequestsAsync();
        }
        else
            ToastService.Error(result.ErrorMessage);
    }

    private async Task ApproveAsync(OvertimeRequestDTO request)
    {
        var result = await ApiService.PutApiDataAsync(
            $"api/overtime-requests/{request.Uuid}/approve", null);
        if (result.Item1)
        {
            ToastService.Success("Aprobada");
            await LoadRequestsAsync();
        }
        else
            ToastService.Error(result.Item2);
    }

    private async Task RejectAsync(OvertimeRequestDTO request)
    {
        var result = await ApiService.DeleteApiDataAsync(
            $"api/overtime-requests/{request.Uuid}");
        if (result.Item1)
        {
            ToastService.Success("Rechazada");
            await LoadRequestsAsync();
        }
        else
            ToastService.Error(result.Item2);
    }

    // ... más métodos
}
```

**Entregables:**
- Página `/horas-extras` funcionando
- UI completa
- End-to-end funcionando

**Responsable:** Frontend  
**Duración:** 2-3 días

---

### ?? FASE 3: CONTRATO DE EMPLEADO (2-3 días)

**Semanas: 3-4**

**Tareas:**
1. Crear página `/empleados/{uuid}/contrato` o modal
2. Mostrar contrato actual
3. Editar salario base
4. Cambiar frecuencia de pago
5. Historial de cambios (opcional)

**Código a implementar:**

```razor
@page "/empleados/{employeeUuid:guid}/contrato"
@using FrontendTFG.DTOs.RRHH

<h1>Contrato Laboral</h1>

<div class="card">
    <div class="card-header">
        <h5>Información Contractual</h5>
    </div>
    <div class="card-body">
        <div class="row">
            <div class="col-md-6">
                <div class="mb-3">
                    <label class="form-label">Salario Base Actual</label>
                    <input type="text" class="form-control" 
                        @bind="@_contract.BaseSalary" disabled />
                </div>
            </div>
            <div class="col-md-6">
                <div class="mb-3">
                    <label class="form-label">Moneda</label>
                    <input type="text" class="form-control" 
                        @bind="@_contract.Currency" disabled />
                </div>
            </div>
        </div>

        <div class="row">
            <div class="col-md-6">
                <div class="mb-3">
                    <label class="form-label">Frecuencia de Pago</label>
                    <select class="form-select" @bind="@_contract.PayFrequency">
                        <option value="MONTHLY">Mensual</option>
                        <option value="BIWEEKLY">Quincenal</option>
                        <option value="WEEKLY">Semanal</option>
                    </select>
                </div>
            </div>
            <div class="col-md-6">
                <div class="mb-3">
                    <label class="form-label">Tipo de Salario</label>
                    <select class="form-select" @bind="@_contract.SalaryType">
                        <option value="FIXED">Fijo</option>
                        <option value="VARIABLE">Variable</option>
                    </select>
                </div>
            </div>
        </div>

        <div class="mb-3">
            <h6>Editar Salario Base</h6>
            <div class="input-group">
                <input type="number" class="form-control" 
                    @bind="@_newSalary" placeholder="Nuevo salario" step="0.01" />
                <button class="btn btn-primary" @onclick="UpdateSalaryAsync">
                    Actualizar Salario
                </button>
            </div>
        </div>

        <div class="mt-4">
            <button class="btn btn-success" @onclick="SaveAsync">
                Guardar Cambios
            </button>
            <button class="btn btn-secondary" @onclick="GoBack">
                Volver
            </button>
        </div>
    </div>
</div>

@code {
    [Parameter]
    public Guid EmployeeUuid { get; set; }

    private EmploymentContractDTO _contract = new();
    private decimal _newSalary;
    private bool _isLoading;

    protected override async Task OnInitializedAsync()
    {
        await LoadContractAsync();
    }

    private async Task LoadContractAsync()
    {
        var result = await ApiService.GetApiDataAsync<EmploymentContractDTO>(
            $"api/employment-contracts/employee/{EmployeeUuid}");
        if (result.IsSuccess && result.Data is not null)
            _contract = result.Data;
    }

    private async Task UpdateSalaryAsync()
    {
        if (_newSalary <= 0)
        {
            ToastService.Warning("Ingresa un salario válido");
            return;
        }

        var dto = new { BaseSalary = _newSalary };
        var result = await ApiService.PutApiDataAsync(
            $"api/employment-contracts/{_contract.Uuid}", dto);

        if (result.Item1)
        {
            ToastService.Success("Salario actualizado");
            _newSalary = 0;
            await LoadContractAsync();
        }
        else
            ToastService.Error(result.Item2);
    }

    private async Task SaveAsync()
    {
        var dto = new
        {
            _contract.BaseSalary,
            _contract.PayFrequency,
            _contract.SalaryType
        };

        var result = await ApiService.PutApiDataAsync(
            $"api/employment-contracts/{_contract.Uuid}", dto);

        if (result.Item1)
        {
            ToastService.Success("Contrato actualizado");
            await LoadContractAsync();
        }
        else
            ToastService.Error(result.Item2);
    }

    private void GoBack() => /* Navigation.NavigateTo("/empleados"); */
}
```

**Entregables:**
- Página de contrato funcionando
- Edición de salario
- Cambio de frecuencia

**Responsable:** Frontend  
**Duración:** 2-3 días

---

### ?? FASE 4: BONOS MANUALES (2-3 días)

**Semanas: 4-5**

**Tareas:**
1. Modal "Agregar Earning" en `/nomina`
2. Seleccionar tipo de ingreso
3. Ingresar monto
4. Recalcular colilla

**Código a implementar:**

```razor
<!-- En página Nomina.razor, agregar botón -->
<button class="btn btn-success btn-sm" @onclick="@(() => OpenAddEarningModal(payslip))">
    ? Agregar Earning
</button>

<!-- Modal -->
@if (_showAddEarningModal && _selectedPayslip != null)
{
    <div class="modal fade show d-block" style="background: rgba(0,0,0,0.4);">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h5>Agregar Earning a Colilla</h5>
                    <button type="button" class="btn-close" @onclick="CloseAddEarningModal"></button>
                </div>
                <div class="modal-body">
                    <div class="mb-3">
                        <label class="form-label">Tipo de Ingreso</label>
                        <select class="form-select" @bind="_earningTypeUuid">
                            <option value="">Seleccionar...</option>
                            @foreach (var type in _earningTypes)
                            {
                                <option value="@type.Uuid">@type.Name</option>
                            }
                        </select>
                    </div>
                    <div class="mb-3">
                        <label class="form-label">Monto</label>
                        <input type="number" class="form-control" 
                            @bind="_earningAmount" step="0.01" />
                    </div>
                </div>
                <div class="modal-footer">
                    <button class="btn btn-secondary" @onclick="CloseAddEarningModal">
                        Cancelar
                    </button>
                    <button class="btn btn-primary" @onclick="AddEarningAsync">
                        Agregar
                    </button>
                </div>
            </div>
        </div>
    </div>
}

@code {
    private bool _showAddEarningModal;
    private PayslipDTO _selectedPayslip;
    private string _earningTypeUuid;
    private decimal _earningAmount;
    private List<EarningTypeDTO> _earningTypes = new();

    private void OpenAddEarningModal(PayslipDTO payslip)
    {
        _selectedPayslip = payslip;
        _showAddEarningModal = true;
        LoadEarningTypes();
    }

    private void CloseAddEarningModal()
    {
        _showAddEarningModal = false;
        _selectedPayslip = null;
    }

    private async Task LoadEarningTypes()
    {
        var result = await ApiService.GetApiDataAsync<List<EarningTypeDTO>>(
            "api/earning-types/");
        if (result.IsSuccess && result.Data is not null)
            _earningTypes = result.Data;
    }

    private async Task AddEarningAsync()
    {
        if (string.IsNullOrEmpty(_earningTypeUuid) || _earningAmount <= 0)
        {
            ToastService.Warning("Completa todos los campos");
            return;
        }

        var dto = new
        {
            EarningTypeUuid = Guid.Parse(_earningTypeUuid),
            Units = 1,
            Rate = _earningAmount,
            Amount = _earningAmount
        };

        var result = await ApiService.PostApiDataAsync(
            $"api/payslip-earnings/{_selectedPayslip.Uuid}", dto);

        if (result.IsSuccess)
        {
            ToastService.Success("Earning agregado");
            CloseAddEarningModal();
            await LoadPayslipsAsync(); // Recargar tabla
        }
        else
            ToastService.Error(result.ErrorMessage);
    }
}
```

**Entregables:**
- Modal funcionando
- Agregar earnings
- Recálculo automático

**Responsable:** Frontend  
**Duración:** 2-3 días

---

### ?? FASE 5: HORARIOS DE TRABAJO (2-3 días)

**Semanas: 5-6**

**Tareas:**
1. Crear página `/horarios`
2. CRUD de horarios
3. Asignación a empleados
4. Validación en asistencia (opcional)

**Entregables:**
- Página de horarios
- CRUD completo
- Asignación a empleados

**Responsable:** Frontend  
**Duración:** 2-3 días

---

## PARTE 6: TIMELINE RESUMIDO

```
FASE 0: Preparación
?? Duración: 1-2 días
?? Inicio: Semana 1
?? Fin: Semana 1

FASE 1: Deducciones Porcentuales (CRÍTICO)
?? Backend: 3-4 días
?? Frontend: 2-3 días
?? Inicio: Semana 1
?? Fin: Semana 2

FASE 2: Horas Extras (CRÍTICO)
?? Backend: 1 día (ya existe)
?? Frontend: 2-3 días
?? Inicio: Semana 2
?? Fin: Semana 3

FASE 3: Contrato de Empleado
?? Duración: 2-3 días
?? Inicio: Semana 3
?? Fin: Semana 4

FASE 4: Bonos Manuales
?? Duración: 2-3 días
?? Inicio: Semana 4
?? Fin: Semana 4

FASE 5: Horarios de Trabajo
?? Duración: 2-3 días
?? Inicio: Semana 5
?? Fin: Semana 6

TOTAL: 6 SEMANAS (1.5 MESES APROX)
```

---

## PARTE 7: MATRIZ DE PRIORIZACIÓN

```
???????????????????????????????????????????????????????????????????????????????????
? Feature                         ? Crítico  ? Impacto  ? Esfuerzo ? Prioridad    ?
???????????????????????????????????????????????????????????????????????????????????
? Deducciones Porcentuales        ? SÍ (??)  ? ALTO     ? 6h       ? 1?? INMEDIATO ?
? Horas Extras UI                 ? SÍ (??)  ? ALTO     ? 4h       ? 2?? INMEDIATO ?
? Contrato de Empleado            ? NO (??)  ? MEDIO    ? 6h       ? 3?? PRÓXIMO   ?
? Bonos Manuales                  ? NO (??)  ? MEDIO    ? 3h       ? 4?? PRÓXIMO   ?
? Horarios de Trabajo             ? NO (??)  ? BAJO     ? 6h       ? 5?? DESPUÉS   ?
???????????????????????????????????????????????????????????????????????????????????
```

---

## PARTE 8: RECOMENDACIONES FINALES

### ? PRIMERO (Semanas 1-2)
1. **Deducciones Porcentuales** - Base para todo lo demás
2. **Horas Extras** - Feature pedida con alta frecuencia

### ?? LUEGO (Semanas 3-4)
3. **Bonos Manuales** - Complementa nómina
4. **Contrato de Empleado** - Flexibilidad en salarios

### ?? DESPUÉS
5. **Horarios de Trabajo** - Nice-to-have
6. **Reportes avanzados** - Análisis

---

## RESUMEN: TU SISTEMA ACTUAL

```
? COMPLETO (95%):
   • Nómina funcional
   • Deducciones fijas
   • Aguinaldo
   • Liquidación
   • Asistencia
   • Permisos

?? INCOMPLETO (50%):
   • Deducciones porcentuales (Lógica NO)
   • Horas extras (Backend ?, Frontend ?)
   • Bonos manuales (Backend ?, Frontend ?)
   • Contrato editable (Backend ?, Frontend ?)
   • Horarios (Backend ?, Frontend ?)

? NO IMPLEMENTADO:
   • Multi-empresa
   • Reportes avanzados
```

**Evaluación final: 8.5/10 - Excelente base, necesita completar detalles** ??
