using WinGetPackageManager.Abstractions;
using WinGetJet.Applications.Models;

namespace WinGetJet.Applications.Services;

public static class InstallationOperationStateHelper
{
    public static InstallationResultStatus ToModel(this PackageInstallStatus status) => status switch
    {
        PackageInstallStatus.Ok => InstallationResultStatus.Success,
        PackageInstallStatus.BlockedByPolicy => InstallationResultStatus.BlockedByPolicy,
        PackageInstallStatus.CatalogError => InstallationResultStatus.CatalogError,
        PackageInstallStatus.InternalError => InstallationResultStatus.InternalError,
        PackageInstallStatus.InvalidOptions => InstallationResultStatus.InvalidOptions,
        PackageInstallStatus.DownloadError => InstallationResultStatus.DownloadError,
        PackageInstallStatus.InstallError => InstallationResultStatus.InstallationError,
        PackageInstallStatus.ManifestError => InstallationResultStatus.ManifestError,
        PackageInstallStatus.NoApplicableInstallers => InstallationResultStatus.NoApplicableInstallers,
        PackageInstallStatus.NoApplicableUpgrade => InstallationResultStatus.NoApplicableUpgrade,
        PackageInstallStatus.PackageAgreementsNotAccepted => InstallationResultStatus.PackageAgreementsNotAccepted,
        _ => throw new NotSupportedException($"Unsupported PackageInstallStatus: {status}"),
    };

    public static InstallationResultStatus ToModel(this PackageUninstallStatus status) => status switch
    {
        PackageUninstallStatus.Ok => InstallationResultStatus.Success,
        PackageUninstallStatus.BlockedByPolicy => InstallationResultStatus.BlockedByPolicy,
        PackageUninstallStatus.CatalogError => InstallationResultStatus.CatalogError,
        PackageUninstallStatus.InternalError => InstallationResultStatus.InternalError,
        PackageUninstallStatus.InvalidOptions => InstallationResultStatus.InvalidOptions,
        PackageUninstallStatus.UninstallError => InstallationResultStatus.InstallationError,
        PackageUninstallStatus.ManifestError => InstallationResultStatus.ManifestError,
        _ => throw new NotSupportedException($"Unsupported PackageUninstallStatus: {status}"),
    };
}
