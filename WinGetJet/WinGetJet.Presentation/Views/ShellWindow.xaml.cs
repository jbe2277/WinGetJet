using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System.ComponentModel;
using System.Waf.Applications;
using System.Waf.Foundation;
using Windows.Graphics;
using Windows.UI.ViewManagement;
using WinGetJet.Applications.Services;
using WinGetJet.Applications.ViewModels;

namespace WinGetJet.Presentation.Views;

public sealed partial class ShellWindow : Window, IShellView
{
    private readonly ThrottledAction updateFilterAction;
    private readonly UISettings uiSettings = new();
    private bool isLoadingViewClosing;

    public ShellWindow()
    {
        updateFilterAction = new ThrottledAction(UpdateFilter, ThrottledActionMode.InvokeOnlyIfIdleForDelayTime, TimeSpan.FromMilliseconds(300));
        InitializeComponent();
        AppWindow.SetIcon("Assets/AppIcon.ico");
        // TODO: Adapt the value for the width as this value is not independent of the DPI scaling.
        AppWindow.Resize(new SizeInt32(1560, AppWindow.Size.Height));

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
    }

    public ShellViewModel ViewModel => (ShellViewModel)DataContext!;

    public object? DataContext { get; set; }

    public object? ContentPage 
    { 
        get => RootFrame.Content;
        set => RootFrame.Content = value;
    }

    public string ProductName => ApplicationInfo.ProductName;

    public event EventHandler? ShowLogRequested;

    private void RootGridLoaded(object sender, RoutedEventArgs e)
    {
        ViewModel.PropertyChanged += ViewModelPropertyChanged;
        UpdateLoadingState();
    }

    private void ViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShellViewModel.IsLoading)) UpdateLoadingState();
    }

    private async void UpdateLoadingState()
    {
        if (isLoadingViewClosing || DataContext is not ShellViewModel { IsLoading: false }) return;
        isLoadingViewClosing = true;
        SearchBox.IsEnabled = true;
        RootFrame.IsEnabled = true;
        if (uiSettings.AnimationsEnabled) ContentRevealStoryboard.Begin();
        else RootFrame.Opacity = 1;
        await LoadingControl.HideAsync();
        RootGrid.Children.Remove(LoadingControl);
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

    private void ShowLog(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        ShowLogRequested?.Invoke(this, EventArgs.Empty);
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
