using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace ModernCVProject.Admin.Components.Fields;

/// <summary>Bütün form alanlarının ortak kısmı: etiket, ipucu, hata iletisi ve erişilebilirlik bağlantıları.</summary>
public abstract class FieldBase<T> : ComponentBase, IDisposable
{
    private EditContext? _subscribed;

    [CascadingParameter] protected EditContext Form { get; set; } = null!;
    [CascadingParameter(Name = "ReadOnly")] protected bool ReadOnly { get; set; }

    [Parameter, EditorRequired] public string Label { get; set; } = "";
    [Parameter] public T? Value { get; set; }
    [Parameter] public EventCallback<T?> ValueChanged { get; set; }
    [Parameter] public Expression<Func<T?>>? ValueExpression { get; set; }
    [Parameter] public bool Required { get; set; }
    [Parameter] public bool Wide { get; set; }
    /// <summary>Arapça gibi sağdan sola yazılan metinler için.</summary>
    [Parameter] public bool Rtl { get; set; }
    [Parameter] public string? Hint { get; set; }

    protected FieldIdentifier Field { get; private set; }
    protected string Id => "x-" + Field.FieldName;
    protected string? Direction => Rtl ? "rtl" : null;
    protected string? Error => Form.GetValidationMessages(Field).FirstOrDefault();
    protected string? Invalid => Error is null ? null : "true";

    protected override void OnParametersSet()
    {
        Field = FieldIdentifier.Create(ValueExpression ?? throw new InvalidOperationException("Alan @bind-Value ile kullanılmalı."));
        if (_subscribed == Form) return;
        Unsubscribe();
        _subscribed = Form;
        Form.OnValidationStateChanged += OnValidationChanged;
    }

    protected async Task SetAsync(T? value)
    {
        Value = value;
        await ValueChanged.InvokeAsync(value);
        Form.NotifyFieldChanged(Field);
    }

    private void OnValidationChanged(object? sender, ValidationStateChangedEventArgs e) => _ = InvokeAsync(StateHasChanged);

    private void Unsubscribe()
    {
        if (_subscribed is not null) _subscribed.OnValidationStateChanged -= OnValidationChanged;
    }

    public void Dispose()
    {
        Unsubscribe();
        GC.SuppressFinalize(this);
    }
}
