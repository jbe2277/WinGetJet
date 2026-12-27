using Microsoft.Management.Deployment;
using WinGetPackageManager.Abstractions;

namespace WinGetPackageManager.ComInterop;

internal static class Mapper
{
    public static InstallerScope ToAbstraction(this PackageInstallerScope x) => x switch
    {
        PackageInstallerScope.User => InstallerScope.User,
        PackageInstallerScope.System => InstallerScope.System,
        _ => InstallerScope.Unknown
    };

    public static PackageElevation ToAbstraction(this ElevationRequirement x) => x switch
    {
        ElevationRequirement.ElevationRequired => PackageElevation.Required,
        ElevationRequirement.ElevationProhibited => PackageElevation.Prohibited,
        ElevationRequirement.ElevatesSelf => PackageElevation.ElevatesSelf,
        _ => PackageElevation.Unknown
    };

    public static PackageInstallStatus ToAbstraction(this InstallResultStatus x) => x switch
    {
        InstallResultStatus.Ok => PackageInstallStatus.Ok,
        InstallResultStatus.BlockedByPolicy => PackageInstallStatus.BlockedByPolicy,
        InstallResultStatus.CatalogError => PackageInstallStatus.CatalogError,
        InstallResultStatus.InternalError => PackageInstallStatus.InternalError,
        InstallResultStatus.InvalidOptions => PackageInstallStatus.InvalidOptions,
        InstallResultStatus.DownloadError => PackageInstallStatus.DownloadError,
        InstallResultStatus.InstallError => PackageInstallStatus.InstallError,
        InstallResultStatus.ManifestError => PackageInstallStatus.ManifestError,
        InstallResultStatus.NoApplicableInstallers => PackageInstallStatus.NoApplicableInstallers,
        InstallResultStatus.NoApplicableUpgrade => PackageInstallStatus.NoApplicableUpgrade,
        InstallResultStatus.PackageAgreementsNotAccepted => PackageInstallStatus.PackageAgreementsNotAccepted,
        _ => throw new NotSupportedException($"Unsupported InstallResultStatus: {x}")
    };

    public static PackageUninstallStatus ToAbstraction(this UninstallResultStatus x) => x switch
    {
        UninstallResultStatus.Ok => PackageUninstallStatus.Ok,
        UninstallResultStatus.BlockedByPolicy => PackageUninstallStatus.BlockedByPolicy,
        UninstallResultStatus.CatalogError => PackageUninstallStatus.CatalogError,
        UninstallResultStatus.InternalError => PackageUninstallStatus.InternalError,
        UninstallResultStatus.InvalidOptions => PackageUninstallStatus.InvalidOptions,
        UninstallResultStatus.UninstallError => PackageUninstallStatus.UninstallError,
        UninstallResultStatus.ManifestError => PackageUninstallStatus.ManifestError,
        _ => throw new NotSupportedException($"Unsupported UninstallResultStatus: {x}")
    };

    public static PackageInstallProgress ToAbstraction(this InstallProgress x) =>
        new(x.BytesDownloaded, x.BytesRequired, x.DownloadProgress, x.InstallationProgress);

    public static PackageUninstallProgress ToAbstraction(this UninstallProgress x) => new(x.UninstallationProgress);
}
