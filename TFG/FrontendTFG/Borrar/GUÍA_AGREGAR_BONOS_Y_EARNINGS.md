# ?? GUÍA: CÓMO AGREGAR BONOS Y EARNINGS A LA NÓMINA

## Resumen Ejecutivo

Tienes **3 formas** de agregar bonificaciones/earnings a un empleado:

1. **Bonos Manuales en Nómina** (Nuevo - por implementar)
2. **Horas Extras** (Existe tabla, falta frontend)
3. **Aguinaldo** (Ya implementado ?)

---

## 1. BONOS MANUALES EN NÓMINA ??

### Problema Actual
La tabla `PayslipEarning` existe y funciona, pero **no hay interface** para agregar earnings manuales durante la nómina.

### Solución: Agregar Modal en /nomina

#### A. Endpoint Backend (Crear si no existe)
```csharp
// ApiBackend/Endpoints/PayslipEarningEndpoints.cs (NUEVO)

public static class PayslipEarningEndpoints
{
    public static void MapPayslipEarningEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/payslip-earnings")
            .WithTags("Payslip Earnings")
            .RequireAuthorization();

        // POST: Agregar earning a colilla
        group.MapPost("/{payslipUuid}", CreateEarning)
            .Produces<PayslipEarningDTO>(StatusCodes.Status201Created)
            .WithName("CreatePayslipEarning");

        // DELETE: Eliminar earning
        group.MapDelete("/{uuid}", DeleteEarning)
            .Produces(StatusCodes.Status200OK)
            .WithName("DeletePayslipEarning");

        // GET: Listar earnings de una colilla
        group.MapGet("/payslip/{payslipUuid}", GetPayslipEarnings)
            .Produces<List<PayslipEarningDTO>>(StatusCodes.Status200OK)
            .WithName("GetPayslipEarnings");
    }

    private static async Task<IResult> CreateEarning(
        Guid payslipUuid,
        CreatePayslipEarningDTO dto,
        PayslipEarningUseCase useCase)
    {
        var result = await useCase.AddEarning(payslipUuid, dto);
        return result.IsSuccess 
            ? Results.Created($"/api/payslip-earnings/{result.Data.Uuid}", result.Data)
            : Results.BadRequest(result.ErrorMessage);
    }

    private static async Task<IResult> DeleteEarning(
        Guid uuid,
        PayslipEarningUseCase useCase)
    {
        var result = await useCase.DeleteEarning(uuid);
        return result ? Results.Ok() : Results.NotFound();
    }

    private static async Task<IResult> GetPayslipEarnings(
        Guid payslipUuid,
        PayslipEarningUseCase useCase)
    {
        var earnings = await useCase.GetByPayslip(payslipUuid);
        return Results.Ok(earnings);
    }
}
```

#### B. Use Case (Crear)
```csharp
// Aplicacion/UseCases/PayslipEarningUseCase.cs (NUEVO)

public class PayslipEarningUseCase
{
    private readonly TFGContext _context;

    public PayslipEarningUseCase(TFGContext context)
    {
        _context = context;
    }

    public async Task<Result<PayslipEarningDTO>> AddEarning(
        Guid payslipUuid,
        CreatePayslipEarningDTO dto)
    {
        try
        {
            var payslip = await _context.Payslips
                .Include(p => p.PayslipEarnings)
                .FirstOrDefaultAsync(p => p.Uuid == payslipUuid);

            if (payslip is null)
                return Result<PayslipEarningDTO>.Error("Colilla no encontrada");

            var earningType = await _context.EarningTypes
                .FirstOrDefaultAsync(e => e.Uuid == dto.EarningTypeUuid);

            if (earningType is null)
                return Result<PayslipEarningDTO>.Error("Tipo de ingreso no válido");

            var earning = new PayslipEarning
            {
                Uuid = Guid.NewGuid(),
                PayslipUuid = payslipUuid,
                EarningTypeUuid = dto.EarningTypeUuid,
                Units = dto.Units,
                Rate = dto.Rate,
                Amount = dto.Units * dto.Rate,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.PayslipEarnings.Add(earning);

            // Recalcular total de la colilla
            payslip.GrossEarnings = payslip.PayslipEarnings
                .Sum(e => e.Amount) + earning.Amount;

            await _context.SaveChangesAsync();

            return Result<PayslipEarningDTO>.Success(
                new PayslipEarningDTO
                {
                    Uuid = earning.Uuid,
                    EarningTypeName = earningType.Name,
                    Units = earning.Units,
                    Rate = earning.Rate,
                    Amount = earning.Amount
                });
        }
        catch (Exception ex)
        {
            return Result<PayslipEarningDTO>.Error($"Error: {ex.Message}");
        }
    }

    public async Task<bool> DeleteEarning(Guid uuid)
    {
        var earning = await _context.PayslipEarnings.FindAsync(uuid);
        if (earning is null) return false;

        var payslip = await _context.Payslips
            .Include(p => p.PayslipEarnings)
            .FirstOrDefaultAsync(p => p.Uuid == earning.PayslipUuid);

        _context.PayslipEarnings.Remove(earning);

        // Recalcular
        payslip.GrossEarnings = payslip.PayslipEarnings
            .Where(e => e.Uuid != uuid)
            .Sum(e => e.Amount);

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<PayslipEarningDTO>> GetByPayslip(Guid payslipUuid)
    {
        return await _context.PayslipEarnings
            .Where(e => e.PayslipUuid == payslipUuid)
            .Include(e => e.EarningTypeUu)
            .Select(e => new PayslipEarningDTO
            {
                Uuid = e.Uuid,
                EarningTypeName = e.EarningTypeUu.Name,
                Units = e.Units,
                Rate = e.Rate,
                Amount = e.Amount
            })
            .ToListAsync();
    }
}
```

#### C. DTOs
```csharp
// Aplicacion/DTOs/Payrolls/CreatePayslipEarningDTO.cs (NUEVO)

public class CreatePayslipEarningDTO
{
    public Guid EarningTypeUuid { get; set; }
    public decimal Units { get; set; } = 1;
    public decimal Rate { get; set; }
    public string? Description { get; set; }
}

// Aplicacion/DTOs/Payrolls/PayslipEarningDTO.cs
public class PayslipEarningDTO
{
    public Guid Uuid { get; set; }
    public string EarningTypeName { get; set; }
    public decimal Units { get; set; }
    public decimal Rate { get; set; }
    public decimal Amount { get; set; }
}
```

#### D. Frontend - Agregar Modal en Nomina.razor
```razor
<!-- Agregar botón en tabla de colillas -->
<button class="btn btn-sm btn-success" @onclick="@(() => OpenAddEarningModal(payslip))">
    ? Agregar Earning
</button>

<!-- Modal para agregar earning -->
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
                            @foreach (var earning in _earningTypes)
                            {
                                <option value="@earning.Uuid">@earning.Name</option>
                            }
                        </select>
                    </div>
                    <div class="mb-3">
                        <label class="form-label">Unidades</label>
                        <input type="number" class="form-control" @bind="_earningUnits" step="0.01" />
                    </div>
                    <div class="mb-3">
                        <label class="form-label">Tarifa/Monto</label>
                        <input type="number" class="form-control" @bind="_earningRate" step="0.01" />
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-secondary" @onclick="CloseAddEarningModal">Cancelar</button>
                    <button type="button" class="btn btn-primary" @onclick="AddEarningAsync">Agregar</button>
                </div>
            </div>
        </div>
    </div>
}

@code {
    private bool _showAddEarningModal;
    private PayslipDTO _selectedPayslip;
    private string _earningTypeUuid;
    private decimal _earningUnits = 1;
    private decimal _earningRate;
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
        _earningTypeUuid = "";
        _earningUnits = 1;
        _earningRate = 0;
    }

    private async Task LoadEarningTypes()
    {
        var result = await ApiService.GetApiDataAsync<List<EarningTypeDTO>>("api/earning-types/");
        if (result.IsSuccess && result.Data is not null)
            _earningTypes = result.Data;
    }

    private async Task AddEarningAsync()
    {
        if (string.IsNullOrEmpty(_earningTypeUuid) || _earningRate <= 0)
        {
            ToastService.Warning("Completa todos los campos");
            return;
        }

        var dto = new
        {
            EarningTypeUuid = Guid.Parse(_earningTypeUuid),
            Units = _earningUnits,
            Rate = _earningRate
        };

        var result = await ApiService.PostApiDataAsync<PayslipEarningDTO>(
            $"api/payslip-earnings/{_selectedPayslip.Uuid}", dto);

        if (result.IsSuccess)
        {
            ToastService.Success("Earning agregado");
            CloseAddEarningModal();
            await LoadPayslipsAsync(); // Recargar
        }
        else
            ToastService.Error(result.ErrorMessage);
    }
}
```

---

## 2. HORAS EXTRAS (Frontend Faltante)

### Backend Status
? **Tablas existen:** OvertimeRequest, OvertimeEntry  
? **Use Cases existen:** OvertimeUseCase  
? **Endpoints existen:** OvertimeEndpoints  

### Lo que falta:
? **Página para gestionar horas extras**

### Crear: OvertimeManagement.razor

```razor
@page "/horas-extras"
@attribute [Authorize(Roles = "Colaborador,Director,RRHH")]
@using FrontendTFG.DTOs.RRHH
@inject ApiService ApiService
@inject IToastService ToastService

<h1>Gestión de Horas Extras</h1>

<ul class="nav nav-tabs mb-3">
    <li class="nav-item">
        <a class="nav-link @(_activeTab == "solicitudes" ? "active" : "")" 
           @onclick="@(() => _activeTab = "solicitudes")">
            Mis Solicitudes
        </a>
    </li>
    @if (IsDirector || IsRRHH)
    {
        <li class="nav-item">
            <a class="nav-link @(_activeTab == "pendientes" ? "active" : "")" 
               @onclick="@(() => _activeTab = "pendientes")">
                Pendientes de Aprobar
            </a>
        </li>
    }
</ul>

@if (_activeTab == "solicitudes")
{
    <button class="btn btn-primary mb-3" @onclick="OpenNewRequestModal">Nueva Solicitud</button>
    
    <!-- Tabla de solicitudes -->
    <div class="table-responsive">
        <table class="table">
            <thead>
                <tr>
                    <th>Fecha</th>
                    <th>Horas Solicitadas</th>
                    <th>Estado</th>
                    <th>Acciones</th>
                </tr>
            </thead>
            <tbody>
                @foreach (var req in _overtimeRequests)
                {
                    <tr>
                        <td>@req.RequestDate.ToShortDateString()</td>
                        <td>@req.HoursRequested</td>
                        <td>
                            <span class="badge @GetStatusClass(req.Status)">
                                @req.Status
                            </span>
                        </td>
                        <td>
                            @if (req.Status == "PENDING")
                            {
                                <button class="btn btn-sm btn-danger" 
                                    @onclick="@(() => DeleteRequestAsync(req))">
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

@if (_activeTab == "pendientes" && (IsDirector || IsRRHH))
{
    <!-- Tabla de solicitudes pendientes para aprobación -->
    <div class="table-responsive">
        <table class="table">
            <thead>
                <tr>
                    <th>Empleado</th>
                    <th>Fecha</th>
                    <th>Horas Solicitadas</th>
                    <th>Acciones</th>
                </tr>
            </thead>
            <tbody>
                @foreach (var req in _pendingRequests)
                {
                    <tr>
                        <td>@req.EmployeeName</td>
                        <td>@req.RequestDate.ToShortDateString()</td>
                        <td>@req.HoursRequested</td>
                        <td>
                            <button class="btn btn-sm btn-success" 
                                @onclick="@(() => ApproveRequestAsync(req))">
                                Aprobar
                            </button>
                            <button class="btn btn-sm btn-danger" 
                                @onclick="@(() => RejectRequestAsync(req))">
                                Rechazar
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
                    <h5>Nueva Solicitud de Horas Extras</h5>
                    <button type="button" class="btn-close" @onclick="CloseNewRequestModal"></button>
                </div>
                <div class="modal-body">
                    <div class="mb-3">
                        <label class="form-label">Fecha</label>
                        <input type="date" class="form-control" @bind="_requestDate" />
                    </div>
                    <div class="mb-3">
                        <label class="form-label">Horas a Trabajar</label>
                        <input type="number" class="form-control" @bind="_requestHours" step="0.5" />
                    </div>
                    <div class="mb-3">
                        <label class="form-label">Razón</label>
                        <textarea class="form-control" @bind="_requestReason" rows="3"></textarea>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-secondary" @onclick="CloseNewRequestModal">Cancelar</button>
                    <button type="button" class="btn btn-primary" @onclick="SubmitRequestAsync">Solicitar</button>
                </div>
            </div>
        </div>
    </div>
}

@code {
    private string _activeTab = "solicitudes";
    private bool _showNewRequestModal;
    private List<OvertimeRequestDTO> _overtimeRequests = new();
    private List<OvertimeRequestDTO> _pendingRequests = new();
    
    private DateOnly _requestDate;
    private decimal _requestHours;
    private string _requestReason = "";
    
    private bool IsDirector => /* check role */;
    private bool IsRRHH => /* check role */;

    protected override async Task OnInitializedAsync()
    {
        await LoadRequestsAsync();
    }

    private async Task LoadRequestsAsync()
    {
        var result = await ApiService.GetApiDataAsync<List<OvertimeRequestDTO>>("api/overtime-requests/");
        if (result.IsSuccess && result.Data is not null)
        {
            _overtimeRequests = result.Data.Where(r => r.Status != "APPROVED").ToList();
            _pendingRequests = result.Data.Where(r => r.Status == "PENDING").ToList();
        }
    }

    private void OpenNewRequestModal()
    {
        _showNewRequestModal = true;
    }

    private void CloseNewRequestModal()
    {
        _showNewRequestModal = false;
    }

    private async Task SubmitRequestAsync()
    {
        var dto = new
        {
            RequestDate = _requestDate,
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

    // ... más métodos
}
```

---

## 3. AGUINALDO ? (YA IMPLEMENTADO)

Ver: `/aguinaldo`
- ? Cálculo automático
- ? Marcar como pagado
- ? Descargable

---

## RESUMEN DE IMPLEMENTACIÓN

| Funcionalidad | Estado | Dificultad |
|---|---|---|
| Bonos Manuales en Nómina | ?? Falta Frontend | Media |
| Horas Extras | ?? Falta Frontend | Media |
| Aguinaldo | ? Completo | - |
| Deducciones | ? Completo | - |

¿Cuál quieres que implemente primero? ??
