using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using System.ComponentModel;
using System.Waf.Foundation;
using Windows.Graphics;
using Windows.UI.ViewManagement;
using WinGetJet.Services;
using WinGetJet.ViewModels;

namespace WinGetJet.Views;

public sealed partial class ShellWindow : Window, IShellView
{
    private readonly ThrottledAction updateFilterAction;
    private readonly UISettings uiSettings = new();
    private bool isRootLoaded;
    private bool? isOverlayShown;

    public ShellWindow()
    {
        updateFilterAction = new ThrottledAction(UpdateFilter, ThrottledActionMode.InvokeOnlyIfIdleForDelayTime, TimeSpan.FromMilliseconds(300));
        InitializeComponent();
        AppWindow.SetIcon("Assets/AppIcon.ico");
        AppWindow.Resize(new SizeInt32(1300, AppWindow.Size.Height));

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        // Fade the glow to a fully transparent accent color to avoid a dark fringe at the gradient edge
        if (Application.Current.Resources.TryGetValue("SystemAccentColor", out var accent) && accent is Windows.UI.Color accentColor)
            LoadingGlowEdgeStop.Color = Windows.UI.Color.FromArgb(0, accentColor.R, accentColor.G, accentColor.B);
        ExitStoryboard.Completed += LoadingExitStoryboardCompleted;
    }

    public ShellViewModel ViewModel => (ShellViewModel)DataContext!;

    public object? DataContext 
    { 
        get;
        set
        {
            if (field is INotifyPropertyChanged oldViewModel) oldViewModel.PropertyChanged -= ViewModelPropertyChanged;
            field = value;
            if (field is INotifyPropertyChanged newViewModel) newViewModel.PropertyChanged += ViewModelPropertyChanged;
            UpdateLoadingState();
        }
    }

    public object? ContentPage 
    { 
        get => RootFrame.Content;
        set => RootFrame.Content = value;
    }

    private Storyboard EnterStoryboard => (Storyboard)RootGrid.Resources["LoadingEnterStoryboard"];

    private Storyboard GlowStoryboard => (Storyboard)RootGrid.Resources["LoadingGlowStoryboard"];

    private Storyboard ExitStoryboard => (Storyboard)RootGrid.Resources["LoadingExitStoryboard"];

    private void RootGridLoaded(object sender, RoutedEventArgs e)
    {
        isRootLoaded = true;
        UpdateLoadingState();
    }

    private void ViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShellViewModel.IsLoading)) UpdateLoadingState();
    }

    private void UpdateLoadingState()
    {
        if (!isRootLoaded || DataContext is not ShellViewModel viewModel) return;
        if (viewModel.IsLoading) ShowLoadingOverlay();
        else HideLoadingOverlay();
    }

    private void ShowLoadingOverlay()
    {
        if (isOverlayShown == true) return;
        isOverlayShown = true;
        ExitStoryboard.Stop();
        SearchBox.IsEnabled = false;
        RootFrame.IsEnabled = false;
        RootFrame.Opacity = 0;
        LoadingOverlay.Opacity = 1;
        LoadingOverlay.IsHitTestVisible = true;
        LoadingOverlay.Visibility = Visibility.Visible;
        LoadingProgressRing.IsActive = true;
        if (uiSettings.AnimationsEnabled)
        {
            EnterStoryboard.Begin();
            GlowStoryboard.Begin();
        }
        else LoadingPanel.Opacity = 1;
    }

    private void HideLoadingOverlay()
    {
        if (isOverlayShown == false) return;
        isOverlayShown = false;
        SearchBox.IsEnabled = true;
        RootFrame.IsEnabled = true;
        LoadingOverlay.IsHitTestVisible = false;
        if (uiSettings.AnimationsEnabled) ExitStoryboard.Begin();
        else LoadingExitStoryboardCompleted(null, null);
    }

    private void LoadingExitStoryboardCompleted(object? sender, object? e)
    {
        if (isOverlayShown != false) return;
        EnterStoryboard.Stop();
        GlowStoryboard.Stop();
        LoadingProgressRing.IsActive = false;
        LoadingOverlay.Visibility = Visibility.Collapsed;
        RootFrame.Opacity = 1;
    }

    private void UpdateFilter()
    {
        if (ViewModel.ContentViewModel is IFilterable filterable) filterable.FilterText = SearchBox.Text;
    }

    private void SearchBoxTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason is not AutoSuggestionBoxTextChangeReason.ProgrammaticChange)
            updateFilterAction.InvokeAccumulated();
    }

    private void AppTitleBarSizeChanged(object sender, SizeChangedEventArgs e)
    {
        SearchBox.Width = Math.Clamp(e.NewSize.Width * 0.4, 200, 400);
    }


    internal static InfoBarSeverity ToUI(NotificationSeverity severity) => severity switch
    {
        NotificationSeverity.Info => InfoBarSeverity.Informational,
        NotificationSeverity.Success => InfoBarSeverity.Success,
        NotificationSeverity.Warning => InfoBarSeverity.Warning,
        NotificationSeverity.Error => InfoBarSeverity.Error,
        _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, null)
    };

    internal string NotificationNextButtonText(Notification? notification) => $"{ViewModel.Notifications.IndexOf(notification) + 1}/{ViewModel.Notifications.Count}";
}
