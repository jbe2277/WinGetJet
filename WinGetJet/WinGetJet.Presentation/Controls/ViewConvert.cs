using Microsoft.UI.Xaml;
using System.Globalization;

namespace WinGetJet.Presentation.Controls;

public static class ViewConvert
{
    public static string Format(string format, object? value) => string.Format(CultureInfo.CurrentCulture, format, value);

    public static string Format(string format, object? value1, object? value2) => string.Format(CultureInfo.CurrentCulture, format, value1, value2);

    public static Visibility BoolToVisibility(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    public static bool IsNotNull(object? value) => value is not null;

    public static Visibility IsVisible(object? value) => value switch
    {
        null => Visibility.Collapsed,
        string s => string.IsNullOrWhiteSpace(s) ? Visibility.Collapsed : Visibility.Visible,
        System.Collections.ICollection c => c.Count == 0 ? Visibility.Collapsed : Visibility.Visible,
        _ => Visibility.Visible
    };

    public static Visibility IsAnyVisible(object? value1, object? value2) => IsVisible(value1) == Visibility.Visible ? Visibility.Visible : IsVisible(value2);

    public static string Join(IEnumerable<string>? values) => values is null ? "" : string.Join(", ", values);

    public static bool HasItems(System.Collections.IEnumerable? value) => value switch
    {
        null => false,
        System.Collections.ICollection c => c.Count > 0,
        _ => value.GetEnumerator().MoveNext()
    };

    public static Visibility IsNotVisible(object? value) => IsVisible(value) == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

    public static bool IsNotEmpty(string? value) => !string.IsNullOrEmpty(value);

    public static double ToPercent(double progress) => progress * 100;

    public static string? GetSourceDisplayName(string? source) => source switch
    {
        "winget" => "WinGet",
        "msstore" => "Microsoft Store",
        _ => source
    };
}