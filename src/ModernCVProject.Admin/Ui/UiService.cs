namespace ModernCVProject.Admin.Ui;

// record değil: aynı metinli iki bildirim birbirinden ayrı olmalı
public sealed class Toast(string text, bool isError, Func<Task>? undo)
{
    public string Text => text;
    public bool IsError => isError;
    public Func<Task>? Undo => undo;
}

public sealed record Confirmation(string Title, string Text, string Yes, bool IsDanger, TaskCompletionSource<bool> Answer);

/// <summary>Bildirimler ve onay pencereleri. UiHost bileşeni bunları çizer.</summary>
public sealed class UiService
{
    private const int MaxToasts = 2;
    private readonly List<Toast> _toasts = [];

    public event Action? Changed;

    /// <summary>Kullanıcı kendi adını değiştirince üst çubuk yenilenir.</summary>
    public event Action? ProfileChanged;

    public IReadOnlyList<Toast> Toasts => _toasts;
    public Confirmation? Confirmation { get; private set; }

    public void Success(string text, Func<Task>? undo = null) => _ = ShowAsync(new Toast(text, false, undo));

    public void Error(string text) => _ = ShowAsync(new Toast(text, true, null));

    public void Dismiss(Toast toast)
    {
        if (_toasts.Remove(toast)) Changed?.Invoke();
    }

    public async Task<bool> ConfirmAsync(string title, string text, string yes, bool danger = true)
    {
        var confirmation = new Confirmation(title, text, yes, danger, new TaskCompletionSource<bool>());
        Confirmation = confirmation;
        Changed?.Invoke();
        var answer = await confirmation.Answer.Task;
        Confirmation = null;
        Changed?.Invoke();
        return answer;
    }

    public void NotifyProfileChanged() => ProfileChanged?.Invoke();

    private async Task ShowAsync(Toast toast)
    {
        while (_toasts.Count >= MaxToasts) _toasts.RemoveAt(0);
        _toasts.Add(toast);
        Changed?.Invoke();
        await Task.Delay(toast.Undo is null ? 4500 : 8000);
        Dismiss(toast);
    }
}
