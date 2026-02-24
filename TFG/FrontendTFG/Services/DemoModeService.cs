using Microsoft.JSInterop;

namespace FrontendTFG.Services;

public class DemoModeService
{
    private readonly IJSRuntime _js;

    public DemoModeService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task<DemoModeState> GetStateAsync()
    {
        var enabled = await _js.InvokeAsync<string>("localStorage.getItem", "demo.enabled");
        var roleUuid = await _js.InvokeAsync<string>("localStorage.getItem", "demo.roleUuid");
        var departmentUuid = await _js.InvokeAsync<string>("localStorage.getItem", "demo.departmentUuid");
        var accountUuid = await _js.InvokeAsync<string>("localStorage.getItem", "demo.accountUuid");

        return new DemoModeState
        {
            Enabled = string.Equals(enabled, "true", StringComparison.OrdinalIgnoreCase),
            RoleUuid = roleUuid,
            DepartmentUuid = departmentUuid,
            AccountUuid = accountUuid
        };
    }

    public async Task SaveStateAsync(DemoModeState state)
    {
        await _js.InvokeVoidAsync("localStorage.setItem", "demo.enabled", state.Enabled ? "true" : "false");
        await _js.InvokeVoidAsync("localStorage.setItem", "demo.roleUuid", state.RoleUuid ?? string.Empty);
        await _js.InvokeVoidAsync("localStorage.setItem", "demo.departmentUuid", state.DepartmentUuid ?? string.Empty);
        await _js.InvokeVoidAsync("localStorage.setItem", "demo.accountUuid", state.AccountUuid ?? string.Empty);
    }
}

public class DemoModeState
{
    public bool Enabled { get; set; }
    public string? RoleUuid { get; set; }
    public string? DepartmentUuid { get; set; }
    public string? AccountUuid { get; set; }
}
