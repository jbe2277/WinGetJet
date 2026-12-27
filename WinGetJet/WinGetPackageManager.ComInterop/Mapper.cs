using Microsoft.Management.Deployment;
using Windows.System;
using WinGetPackageManager.Abstractions;

namespace WinGetPackageManager.ComInterop;

internal static class Mapper
{
    public static InstallerType ToAbstraction(this PackageInstallerType x) => x switch
    {
        PackageInstallerType.Inno => InstallerType.Inno,
        PackageInstallerType.Wix => InstallerType.Wix,
        PackageInstallerType.Msi => InstallerType.Msi,
        PackageInstallerType.Nullsoft => InstallerType.Nullsoft,
        PackageInstallerType.Zip => InstallerType.Zip,
        PackageInstallerType.Msix => InstallerType.Msix,
        PackageInstallerType.Exe => InstallerType.Exe,
        PackageInstallerType.Burn => InstallerType.Burn,
        PackageInstallerType.MSStore => InstallerType.MSStore,
        PackageInstallerType.Portable => InstallerType.Portable,
        PackageInstallerType.Font => InstallerType.Font,
        _ => InstallerType.Unknown
    };

    public static InstallerArchitecture ToAbstraction(this ProcessorArchitecture x) => x switch
    {
        ProcessorArchitecture.X86 => InstallerArchitecture.X86,
        ProcessorArchitecture.X64 => InstallerArchitecture.X64,
        ProcessorArchitecture.Arm => InstallerArchitecture.Arm,
        ProcessorArchitecture.Arm64 => InstallerArchitecture.Arm64,
        ProcessorArchitecture.X86OnArm64 => InstallerArchitecture.X86OnArm64,
        ProcessorArchitecture.Neutral => InstallerArchitecture.Neutral,
        _ => InstallerArchitecture.Unknown
    };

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

    public static PackageInstallState ToAbstraction(this PackageInstallProgressState x) => x switch
    {
        PackageInstallProgressState.Queued => PackageInstallState.Queued,
        PackageInstallProgressState.Downloading => PackageInstallState.Downloading,
        PackageInstallProgressState.Installing => PackageInstallState.Installing,
        PackageInstallProgressState.PostInstall => PackageInstallState.PostInstall,
        PackageInstallProgressState.Finished => PackageInstallState.Finished,
        _ => throw new NotSupportedException($"Unsupported PackageInstallProgressState: {x}")
    };

    public static PackageUninstallState ToAbstraction(this PackageUninstallProgressState x) => x switch
    {
        PackageUninstallProgressState.Queued => PackageUninstallState.Queued,
        PackageUninstallProgressState.Uninstalling => PackageUninstallState.Uninstalling,
        PackageUninstallProgressState.PostUninstall => PackageUninstallState.PostUninstall,
        PackageUninstallProgressState.Finished => PackageUninstallState.Finished,
        _ => throw new NotSupportedException($"Unsupported PackageUninstallProgressState: {x}")
    };

    public static PackageInstallProgress ToAbstraction(this InstallProgress x) =>
        new(x.State.ToAbstraction(), x.BytesDownloaded, x.BytesRequired, x.DownloadProgress, x.InstallationProgress);

    public static PackageUninstallProgress ToAbstraction(this UninstallProgress x) => new(x.State.ToAbstraction(), x.UninstallationProgress);
}
