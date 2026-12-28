using Microsoft.UI.Xaml;
using NLog;
using NLog.Targets;
using NLog.Targets.Wrappers;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Waf.Applications;
using System.Waf.Foundation;
using WinGetPackageManager.Abstractions;
using WinGetPackageManager.ComInterop;
using WinGetJet.Applications.Models;
using WinGetJet.Applications.Services;
using WinGetJet.Applications.ViewModels;
using WinGetJet.WinUI.Services;
using WinGetJet.Presentation.Views;

namespace WinGetJet.WinUI;

public partial class App : Application
{
    private static readonly (string loggerNamePattern, LogLevel minLevel)[] logSettings =
    [
        ("WGJ.W", LogLevel.Info),
        ("WGJ.P", LogLevel.Info),
        ("WGJ.A", LogLevel.Info),
    ];

    private readonly TaskScheduler uiTaskScheduler = TaskScheduler.FromCurrentSynchronizationContext();
    private readonly SemaphoreSlim loadDetailsSemaphore = new(16);
    private readonly IWinGetClient winGetClient;
    private readonly AsyncDelegateCommand refreshCommand;
    private readonly AsyncDelegateCommand updateCommand;
    private readonly AsyncDelegateCommand uninstallCommand;
    private ShellWindow shellWindow = null!;
    private ShellViewModel shellViewModel = null!;
    private MainViewModel mainViewModel = null!;


    public App()
    {
        var args = Environment.GetCommandLineArgs();
        if (args.Contains("--UseMock=true", StringComparer.OrdinalIgnoreCase))
            winGetClient = new MockWinGetClient();
        else
            winGetClient = new WinGetClient(new PackageService());

        LogManager.Setup().LoadConfiguration(c =>
        {
            c.Configuration.DefaultCultureInfo = CultureInfo.InvariantCulture;
            var layout = "${date:universalTime=true:format=yyyy-MM-dd HH\\:mm\\:ss.ff} [${level:format=FirstCharacter}] ${processid} ${logger} ${message} ${exception}";
            var fileTarget = c.ForTarget("fileTarget").WriteTo(new AtomicFileTarget
            {
                FileName = LogInfo.LogBaseFileName,
                Layout = layout,
                ArchiveAboveSize = 5_000_000,  // 5 MB
                MaxArchiveFiles = 2,
            }).WithAsync(AsyncTargetWrapperOverflowAction.Block);

            var traceTarget = c.ForTarget("traceTarget").WriteTo(new TraceTarget
            {
                Layout = layout,
                RawWrite = true
            }).WithAsync(AsyncTargetWrapperOverflowAction.Block);

            foreach (var (loggerNamePattern, minLevel) in logSettings)
            {
                c.ForLogger(loggerNamePattern).FilterMinLevel(minLevel).WriteTo(fileTarget).WriteTo(traceTarget);
            }
        });
        refreshCommand = new AsyncDelegateCommand(RefreshPackages);
        // TODO: update and uninstall commands should be disabled when an operation is in progress for the selected app
        updateCommand = new AsyncDelegateCommand(UpdatePackage, CanUpdatePackage);
        uninstallCommand = new AsyncDelegateCommand(UninstallPackage, CanUninstallPackage);
        InitializeComponent();
    }

    protected async override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Log.Default.Info("{0} {1} is starting; OS: {2}; .NET: {3}", ApplicationInfo.ProductName, ApplicationInfo.Version, Environment.OSVersion, Environment.Version);

        shellWindow = new ShellWindow();
        shellWindow.Closed += ShellWindowClosed;
        shellViewModel = new ShellViewModel(shellWindow);
        shellViewModel.Initialize();

        var mainView = new MainView();
        mainViewModel = new MainViewModel(mainView)
        {
            RefreshCommand = refreshCommand,
            UpdateCommand = updateCommand,
            UninstallCommand = uninstallCommand
        };
        mainViewModel.PropertyChanged += MainViewModelPropertyChanged;
        shellViewModel.ContentViewModel = mainViewModel;
        shellViewModel.IsLoading = true;
        shellWindow.Activate();

        mainViewModel.AppsSource.CollectionChanged += AppsSourceCollectionChanged;
        mainViewModel.AppsSource.CollectionItemChanged += AppsSourceCollectionItemChanged;
        try
        {
            var timeStamp = Stopwatch.GetTimestamp();
            var packages = await winGetClient.GetInstalledPackagesAsync();
            foreach (var app in packages.OrderBy(a => a.Name))
                mainViewModel.AppsSource.Add(new AppModel(app.Id, app.Name, app.ProductCodes, app.InstalledVersion));
            mainViewModel.SelectedApp = mainViewModel.AppsView.FirstOrDefault();
            Log.Default.Info($"Retrieved {mainViewModel.AppsView.Count} installed packages in {Stopwatch.GetElapsedTime(timeStamp).TotalSeconds:F2} seconds.");
        }
        catch (Exception ex)
        {
            Log.Default.Error(ex, "Error retrieving installed packages");
            shellViewModel.AddNotification(new("Error retrieving installed packages", ex.Message, NotificationSeverity.Error));
        }
        finally
        {
            shellViewModel.IsLoading = false;
        }
    }

    private async Task RefreshPackages()
    {
        winGetClient.InvalidateCache();
        var packages = await winGetClient.GetInstalledPackagesAsync();
        var appModels = packages.OrderBy(a => a.Name).Select(x => new AppModel(x.Id, x.Name, x.ProductCodes, x.InstalledVersion)).ToArray();
        CollectionHelper.Merge(mainViewModel.AppsSource, appModels, AppModelComparer.Default, null, null, null, moveAction: mainViewModel.AppsSource.Move);
        foreach (var app in mainViewModel.AppsSource)
        {
            app.InstalledVersion = packages.FirstOrDefault(p => p.Id == app.Id)?.InstalledVersion;
            LoadDetails(app);
        }
    }

    private bool CanUpdatePackage() => mainViewModel?.SelectedApp is { SelectedVersion.Version: not null };

    private async Task UpdatePackage()
    {
        var app = mainViewModel.SelectedApp;
        var targetVersion = app?.SelectedVersion;
        if (app is null || targetVersion is null) return;

        var updateViewModel = new UpdateViewModel(new UpdateView())
        {
            App = app,
            TargetVersion = targetVersion,
            TargetVersionDetails = app.SelectedVersionDetails ?? app.DefaultVersionDetails
        };
        if (!updateViewModel.TargetVersionDetails!.InstallRequirements.IsInstallerAvailable)
            updateViewModel.ErrorMessage = "No applicable installer found for this system.";
        updateViewModel.Initialize();
        var dialogTask = updateViewModel.ShowDialogAsync(mainViewModel.View);

        if (!await dialogTask) return;
        Log.Default.Info("User confirmed update of {0} from version {1} to version {2}", app.Id, app.InstalledVersion, targetVersion.Version);
        var state = app.InstallationOperationState;
        state.Operation = InstallationOperation.Upgrade;
        state.Status = InstallationOperationStatus.InProgress;
        state.Reset();
        var upgradeResult = await winGetClient.UpgradeAsync(app.Id, targetVersion, updateViewModel.AgreementsAccepted, x => 
        {
            TaskHelper.Run(() =>
            {
                state.BytesToDownload = x.BytesRequired;
                state.BytesDownloaded = x.BytesDownloaded;
                state.DownloadProgress = x.DownloadProgress;
                state.InstallProgress = Math.Min(x.InstallationProgress, 0.99);
            }, uiTaskScheduler);
        }, CancellationToken.None);
        state.InstallProgress = 1.0;
        state.Status = InstallationOperationStatus.Completed;
        state.Result = upgradeResult.Status.ToModel();
        state.ResultException = upgradeResult.Exception;
        state.ResultErrorCode = upgradeResult.ErrorCode;
        state.IsRebootRequired = upgradeResult.IsRebootRequired;
        Log.Default.Info("Update of {0} to version {1} completed with status {2}", app.Id, targetVersion.Version, upgradeResult);
        shellViewModel.AddNotification(ResultToNotification("Update", $"Update of {app.Name} to version {targetVersion.Version} completed.", 
            $"Update of {app.Name} to version {targetVersion.Version} failed.", app));

        await Task.Delay(TimeSpan.FromSeconds(1));
        await RefreshPackages();
    }

    private bool CanUninstallPackage() => mainViewModel?.SelectedApp is { InstalledVersion: not null };

    private async Task UninstallPackage()
    {
        var app = mainViewModel.SelectedApp;
        if (app is null) return;

        var uninstallViewModel = new UninstallViewModel(new UninstallView()) { App = app };
        uninstallViewModel.Initialize();
        if (!await uninstallViewModel.ShowDialogAsync(mainViewModel.View)) return;
        Log.Default.Info("User confirmed uninstall of {0} version {1}", app.Id, app.InstalledVersion);
        var state = app.InstallationOperationState;
        state.Operation = InstallationOperation.Uninstall;
        state.Status = InstallationOperationStatus.InProgress;
        state.Reset();
        var uninstallResult = await winGetClient.UninstallAsync(app.Id, x =>
        {
            TaskHelper.Run(() => state.InstallProgress = Math.Min(x.UninstallationProgress, 0.99), uiTaskScheduler);
        }, CancellationToken.None);
        
        state.InstallProgress = 1.0;
        state.Status = InstallationOperationStatus.Completed;
        state.Result = uninstallResult.Status.ToModel();
        state.ResultException = uninstallResult.Exception;
        state.ResultErrorCode = uninstallResult.ErrorCode;
        state.IsRebootRequired = uninstallResult.IsRebootRequired;
        Log.Default.Info("Uninstall of {0} completed with status {1}", app.Id, uninstallResult);
        shellViewModel.AddNotification(ResultToNotification("Uninstall", $"Uninstall of {app.Name} completed.", $"Uninstall of {app.Name} failed.", app));

        await Task.Delay(TimeSpan.FromSeconds(1));
        await RefreshPackages();
    }

    private void MainViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.SelectedApp))
        {
            DelegateCommand.RaiseCanExecuteChanged(updateCommand, uninstallCommand);
        }
    }

    private void AppsSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action is not (NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Replace) || e.NewItems is null) return;
        foreach (var app in e.NewItems.OfType<AppModel>()) LoadDetails(app);
    }

    private async void LoadDetails(AppModel app)
    {
        await loadDetailsSemaphore.WaitAsync();
        try
        {
            var details = await winGetClient.LoadDetailsAsync(app.Id, null, CancellationToken.None);
            if (details is not null)
            {
                app.IsUpdateAvailable = details.IsUpdateAvailable;

                var availableVersions = details.AvailableVersions.Where(x => x.Kind == PackageVersionKind.Available).ToArray();
                if (!app.AvailableVersions.SequenceEqual(availableVersions))
                {
                    app.AvailableVersions = availableVersions;
                    app.SelectedVersion = app.AvailableVersions.FirstOrDefault();
                }

                if (!details.VersionDetails.Version.Equals(app.DefaultVersionDetails?.Version))
                {
                    app.DefaultVersionDetails = details.VersionDetails.CreateModel();
                    app.SelectedVersionDetails = app.DefaultVersionDetails;
                    if (app.DefaultVersionDetails.Version.Version is not null) app.VersionDetailsCache[app.DefaultVersionDetails.Version.Version] = app.DefaultVersionDetails;
                }

                app.Icon ??= await IconService.ResolveIconAsync(app);
            }
        }
        catch (Exception ex)
        {
            Log.Default.Error(ex, "Failed to load details for {0}", app.Id);
        }
        finally
        {
            loadDetailsSemaphore.Release();
        }
    }

    private async void AppsSourceCollectionItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(AppModel.SelectedVersion))
        {
            var source = (AppModel)sender!;
            if (source == mainViewModel.SelectedApp) updateCommand.RaiseCanExecuteChanged();
            if (source.SelectedVersion?.Version is not null)
            {
                if (!source.VersionDetailsCache.TryGetValue(source.SelectedVersion.Version, out var versionDetails))
                {
                    var details = await winGetClient.LoadDetailsAsync(source.Id, new(PackageVersionKind.Available, source.SelectedVersion.Version));
                    versionDetails = details?.VersionDetails is null ? null : details.VersionDetails.CreateModel();
                    source.VersionDetailsCache[source.SelectedVersion.Version] = versionDetails;
                }
                source.SelectedVersionDetails = versionDetails;
            }
        }
    }

    private void ShellWindowClosed(object sender, WindowEventArgs args)
    {
        Log.Default.Info("{0} closed", ApplicationInfo.ProductName);
    }

    private static Notification ResultToNotification(string title, string successMessage, string failedMessage, AppModel app)
    {
        var state = app.InstallationOperationState;
        var text = state.Result == InstallationResultStatus.Success ? successMessage : failedMessage;
        if (state.Result != InstallationResultStatus.Success) text += $" (Error code: 0x{state.ResultErrorCode:X8})";
        if (state.ResultException is not null) text += Environment.NewLine + state.ResultException.Message;
        if (state.IsRebootRequired) text += Environment.NewLine + "A reboot is required to complete the installation.";
        var severity = state.Result == InstallationResultStatus.Success ? NotificationSeverity.Success : NotificationSeverity.Error;
        return new(title, text, severity);
    }
}
