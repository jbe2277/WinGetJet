using System.ComponentModel;
using System.Waf.Applications;
using System.Waf.Foundation;
using System.Windows.Input;
using WinGetPackageManager.Abstractions;

namespace WinGetJet.Applications.Models;

public interface IAppModelController
{
    Task UpdatePackage(AppModel app, CancellationToken cancellation = default);
    Task UninstallPackage(AppModel app, CancellationToken cancellation = default);
}

public class AppModel : Model
{
    private readonly AsyncDelegateCommand updateCommand;
    private readonly AsyncDelegateCommand uninstallCommand;

    public AppModel(IAppModelController controller, string id, string name, IReadOnlyList<string> productCodes, string? installedVersion)
    {
        Id = id;
        Name = name;
        ProductCodes = productCodes;
        InstalledVersion = installedVersion;
        InstallationOperationState = new InstallationOperationState();
        updateCommand = new AsyncDelegateCommand(() => controller.UpdatePackage(this), CanUpdatePackage);
        uninstallCommand = new AsyncDelegateCommand(() => controller.UninstallPackage(this), CanUninstallPackage);
        InstallationOperationState.PropertyChanged += InstallationOperationStatePropertyChanged;
    }
    
    public string Id { get; }

    public string Name { get; }

    public IReadOnlyList<string> ProductCodes { get; }

    public string? InstalledVersion { get; set => SetProperty(ref field, value); }

    public bool IsUpdateAvailable { get; set => SetProperty(ref field, value); }

    public IReadOnlyList<PackageVersionKey> AvailableVersions { get; set => SetProperty(ref field, value); } = [];

    public PackageVersionKey? SelectedVersion { get; set => SetProperty(ref field, value); }

    public AppVersionModel? DefaultVersionDetails { get; set => SetProperty(ref field, value); }

    public AppVersionModel? SelectedVersionDetails { get; set => SetProperty(ref field, value); }

    public Dictionary<string, AppVersionModel?> VersionDetailsCache { get; } = [];

    public object? Icon { get; set => SetProperty(ref field, value); }

    public InstallationOperationState InstallationOperationState { get; }

    public ICommand UpdateCommand => updateCommand;

    public ICommand UninstallCommand => uninstallCommand;

    private bool CanUpdatePackage() => SelectedVersion?.Version is not null 
        && SelectedVersion?.Version != InstalledVersion
        && InstallationOperationState.Status is InstallationOperationStatus.None or InstallationOperationStatus.Completed;

    private bool CanUninstallPackage() => InstalledVersion is not null 
        && InstallationOperationState.Status is InstallationOperationStatus.None or InstallationOperationStatus.Completed;

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(SelectedVersion))
        {
            DelegateCommand.RaiseCanExecuteChanged(updateCommand, uninstallCommand);
        }
    }

    private void InstallationOperationStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(InstallationOperationState.Status))
        {
            DelegateCommand.RaiseCanExecuteChanged(updateCommand, uninstallCommand);
        }
    }
}

public record AppVersionModel(PackageVersionKey Version, string? Source, PackageTextLink Publisher, string? Author, string? Description, Uri? PackageUrl,
    Uri? PrivacyUrl, PackageTextLink License, Uri? IconUrl, Uri? PublisherSupportUrl, string? Copyright, PackageTextLink ReleaseNotes,
    IReadOnlyList<PackageTextLink> Documentations, IReadOnlyList<string> Tags, IReadOnlyList<PackageAgreement> Agreements,
    PackageInstallRequirements InstallRequirements);
