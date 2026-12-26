using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
    private bool isLoadingViewClosing;

    public ShellWindow()
    {
        updateFilterAction = new ThrottledAction(UpdateFilter, ThrottledActionMode.InvokeOnlyIfIdleForDelayTime, TimeSpan.FromMilliseconds(300));
        InitializeComponent();
        AppWindow.SetIcon("Assets/AppIcon.ico");
        AppWindow.Resize(new SizeInt32(1300, AppWindow.Size.Height));

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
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

    private void RootGridLoaded(object sender, RoutedEventArgs e)
    {
        isRootLoaded = true;
        UpdateLoadingState();
    }

    private void ViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShellViewModel.IsLoading)) UpdateLoadingState();
    }

    private async void UpdateLoadingState()
    {
        if (!isRootLoaded || isLoadingViewClosing || DataContext is not ShellViewModel { IsLoading: false }) return;
        isLoadingViewClosing = true;
        SearchBox.IsEnabled = true;
        RootFrame.IsEnabled = true;
        if (uiSettings.AnimationsEnabled) ContentRevealStoryboard.Begin();
        else RootFrame.Opacity = 1;
        await LoadingView.HideAsync();
        RootGrid.Children.Remove(LoadingView);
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
