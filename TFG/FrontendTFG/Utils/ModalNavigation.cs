using Microsoft.JSInterop;

namespace FrontendTFG.Utils;

public static class ModalNavigator
{
    private static IJSRuntime? _jsRuntime;

    public static void Initialize(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    private static void EnsureInitialized()
    {
        if (_jsRuntime == null)
            throw new InvalidOperationException(
                "ModalNavigator no ha sido inicializado. " +
                "Asegúrate de llamar ModalNavigator.Initialize(JSRuntime) en App.razor o MainLayout.razor");
    }

    public static async Task ShowAsync(string modalId)
    {
        EnsureInitialized();
        await _jsRuntime!.InvokeVoidAsync("modalHelper.show", modalId);
    }

    public static async Task HideAsync(string modalId)
    {
        EnsureInitialized();
        await _jsRuntime!.InvokeVoidAsync("modalHelper.hide", modalId);
    }

    public static async Task ShowNestedAsync(string currentModalId, string targetModalId)
    {
        EnsureInitialized();
        await _jsRuntime!.InvokeVoidAsync("modalHelper.showNested", currentModalId, targetModalId);
    }
}