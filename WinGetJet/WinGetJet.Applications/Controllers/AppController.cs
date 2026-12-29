using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Waf.Applications;
using System.Waf.Foundation;
using WinGetJet.Applications.Models;
using WinGetJet.Applications.Services;
using WinGetJet.Applications.ViewModels;
using WinGetPackageManager.Abstractions;

namespace WinGetJet.Applications.Controllers;

public interface IAppController
{
    void Initialize();
}

internal class AppController : IAppController
{
    private readonly TaskScheduler uiTaskScheduler = TaskScheduler.FromCurrentSynchronizationContext();
    private readonly SemaphoreSlim loadDetailsSemaphore = new(16);
    private readonly IWinGetClient winGetClient;
    private readonly IIconService iconService;
    private readonly AsyncDelegateCommand refreshCommand;
    private readonly AsyncDelegateCommand updateCommand;
    private readonly AsyncDelegateCommand uninstallCommand;
    private readonly Lazy<ShellViewModel> shellViewModel;
    private readonly Lazy<MainViewModel> mainViewModel;
    private readonly Func<UpdateViewModel> updateViewModelFact;
    private readonly Func<UninstallViewModel> uninstallViewModelFact;

    public AppController(IWinGetClient winGetClient, IIconService iconService, Lazy<ShellViewModel> shellViewModel, Lazy<MainViewModel> mainViewModel, Func<UpdateViewModel> updateViewModelFact, Func<UninstallViewModel> uninstallViewModelFact)
    {
        this.winGetClient = winGetClient;
        this.iconService = iconService;
        this.shellViewModel = shellViewModel;
        this.mainViewModel = mainViewModel;
        this.updateViewModelFact = updateViewModelFact;
        this.uninstallViewModelFact = uninstallViewModelFact;
        refreshCommand = new AsyncDelegateCommand(RefreshPackages);
        // TODO: update and uninstall commands should be disabled when an operation is in progress for the selected app
        updateCommand = new AsyncDelegateCommand(UpdatePackage, CanUpdatePackage);
        uninstallCommand = new AsyncDelegateCommand(UninstallPackage, CanUninstallPackage);
    }

    private ShellViewModel ShellViewModel => shellViewModel.Value;

    private MainViewModel MainViewModel => mainViewModel.Value;

    public async void Initialize()
    {
        ShellViewModel.Initialize();
        ShellViewModel.Closed += (_, _) => Log.Default.Info("{0} closed", ApplicationInfo.ProductName);

        MainViewModel.RefreshCommand = refreshCommand;
        MainViewModel.UpdateCommand = updateCommand;
        MainViewModel.UninstallCommand = uninstallCommand;
        
        MainViewModel.PropertyChanged += MainViewModelPropertyChanged;
        ShellViewModel.ContentViewModel = MainViewModel;
        ShellViewModel.IsLoading = true;
        ShellViewModel.Activate();

        MainViewModel.AppsSource.CollectionChanged += AppsSourceCollectionChanged;
        MainViewModel.AppsSource.CollectionItemChanged += AppsSourceCollectionItemChanged;
        try
        {
            var timeStamp = Stopwatch.GetTimestamp();
            var packages = await winGetClient.GetInstalledPackagesAsync();
            foreach (var app in packages.OrderBy(a => a.Name))
                MainViewModel.AppsSource.Add(new AppModel(app.Id, app.Name, app.ProductCodes, app.InstalledVersion));
            MainViewModel.SelectedApp = MainViewModel.AppsView.FirstOrDefault();
            Log.Default.Info($"Retrieved {MainViewModel.AppsView.Count} installed packages in {Stopwatch.GetElapsedTime(timeStamp).TotalSeconds:F2} seconds.");
        }
        catch (Exception ex)
        {
            Log.Default.Error(ex, "Error retrieving installed packages");
            ShellViewModel.AddNotification(new("Error retrieving installed packages", ex.Message, NotificationSeverity.Error));
        }
        finally
        {
            ShellViewModel.IsLoading = false;
        }
    }

    private async Task RefreshPackages()
    {
        winGetClient.InvalidateCache();
        var packages = await winGetClient.GetInstalledPackagesAsync();
        var appModels = packages.OrderBy(a => a.Name).Select(x => new AppModel(x.Id, x.Name, x.ProductCodes, x.InstalledVersion)).ToArray();
        CollectionHelper.Merge(MainViewModel.AppsSource, appModels, AppModelComparer.Default, null, null, null, moveAction: MainViewModel.AppsSource.Move);
        foreach (var app in MainViewModel.AppsSource)
        {
            app.InstalledVersion = packages.FirstOrDefault(p => p.Id == app.Id)?.InstalledVersion;
            LoadDetails(app);
        }
    }

    private bool CanUpdatePackage() => MainViewModel?.SelectedApp is { SelectedVersion.Version: not null };

    private async Task UpdatePackage()
    {
        var app = MainViewModel.SelectedApp;
        var targetVersion = app?.SelectedVersion;
        if (app is null || targetVersion is null) return;

        var updateViewModel = updateViewModelFact();
        updateViewModel.App = app;
        updateViewModel.TargetVersion = targetVersion;
        updateViewModel.TargetVersionDetails = app.SelectedVersionDetails ?? app.DefaultVersionDetails;
        if (!updateViewModel.TargetVersionDetails!.InstallRequirements.IsInstallerAvailable)
            updateViewModel.ErrorMessage = "No applicable installer found for this system.";
        updateViewModel.Initialize();
        var dialogTask = updateViewModel.ShowDialogAsync(MainViewModel.View);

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
        ShellViewModel.AddNotification(ResultToNotification("Update", $"Update of {app.Name} to version {targetVersion.Version} completed.",
            $"Update of {app.Name} to version {targetVersion.Version} failed.", app));

        await Task.Delay(TimeSpan.FromSeconds(1));
        await RefreshPackages();
    }

    private bool CanUninstallPackage() => MainViewModel?.SelectedApp is { InstalledVersion: not null };

    private async Task UninstallPackage()
    {
        var app = MainViewModel.SelectedApp;
        if (app is null) return;

        var uninstallViewModel = uninstallViewModelFact();
        uninstallViewModel.App = app;
        uninstallViewModel.Initialize();
        if (!await uninstallViewModel.ShowDialogAsync(MainViewModel.View)) return;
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
        ShellViewModel.AddNotification(ResultToNotification("Uninstall", $"Uninstall of {app.Name} completed.", $"Uninstall of {app.Name} failed.", app));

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

                app.Icon ??= await iconService.ResolveIconAsync(app);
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
            if (source == MainViewModel.SelectedApp) updateCommand.RaiseCanExecuteChanged();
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
