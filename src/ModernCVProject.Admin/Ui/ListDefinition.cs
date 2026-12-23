using Microsoft.AspNetCore.Components;

namespace ModernCVProject.Admin.Ui;

/// <summary>Tablo sütunu. Key, servisin sıralama alanıdır.</summary>
public sealed record Column<TDto>(string Key, string Title, RenderFragment<TDto> Cell);

public enum FilterTarget { Status, Group }

public sealed record ListFilter(FilterTarget Target, string Label, IReadOnlyList<(string Value, string Text)> Options)
{
    public static ListFilter For<TEnum>(FilterTarget target, string label) where TEnum : struct, Enum =>
        new(target, label, [.. Enum.GetValues<TEnum>().Select(v => (v.ToString(), Labels.Of(v)))]);
}
