using Microsoft.JSInterop;

namespace ModernCVProject.Admin.Ui;

/// <summary>js/admin.js içindeki işlevler. Sayfa kapanırken gelen çağrılar sessizce geçilir.</summary>
public sealed class BrowserUi(IJSRuntime js)
{
    public Task OpenModalAsync(object dialog) => InvokeAsync("openModal", dialog);
    public Task RestoreFocusAsync() => InvokeAsync("restoreFocus");
    public Task FocusAsync(string elementId) => InvokeAsync("focus", elementId);
    public Task ShowToastsAsync(bool visible) => InvokeAsync("showToasts", visible);
    public Task SubmitAsync(string formId) => InvokeAsync("submit", formId);

    public async Task FocusInvalidAsync()
    {
        await Task.Yield(); // önce hatalar ekrana çizilsin
        await InvokeAsync("focusInvalid");
    }

    private async Task InvokeAsync(string function, params object?[] arguments)
    {
        try
        {
            await js.InvokeVoidAsync($"adminUi.{function}", arguments);
        }
        catch (Exception ex) when (ex is JSDisconnectedException or OperationCanceledException)
        {
            // bağlantı kapanmış
        }
    }
}
