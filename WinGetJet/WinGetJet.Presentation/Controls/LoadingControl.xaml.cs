using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Waf.Applications;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace WinGetJet.Presentation.Controls;

public sealed partial class LoadingControl : UserControl
{
    private readonly UISettings uiSettings = new();

    public LoadingControl()
    {
        InitializeComponent();
        // Fade the glow to a fully transparent accent color to avoid a dark fringe at the gradient edge
        if (Application.Current.Resources.TryGetValue("SystemAccentColor", out var accent) && accent is Color accentColor)
            GlowEdgeStop.Color = Color.FromArgb(0, accentColor.R, accentColor.G, accentColor.B);
        Loaded += LoadedHandler;
        Unloaded += UnloadedHandler;
    }

    public string ProductName => ApplicationInfo.ProductName;

    public Task HideAsync()
    {
        IsHitTestVisible = false;
        if (!uiSettings.AnimationsEnabled) return Task.CompletedTask;
        var tcs = new TaskCompletionSource();
        ExitStoryboard.Completed += (_, _) => tcs.TrySetResult();
        ExitStoryboard.Begin();
        return tcs.Task;
    }

    private void LoadedHandler(object sender, RoutedEventArgs e)
    {
        ProgressRing.IsActive = true;
        if (uiSettings.AnimationsEnabled)
        {
            EnterStoryboard.Begin();
            GlowStoryboard.Begin();
        }
        else ContentPanel.Opacity = 1;
    }

    private void UnloadedHandler(object sender, RoutedEventArgs e)
    {
        EnterStoryboard.Stop();
        GlowStoryboard.Stop();
        ExitStoryboard.Stop();
        ProgressRing.IsActive = false;
    }
}
