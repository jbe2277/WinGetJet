using WinGetPackageManager.Abstractions;

namespace WinGetJet.Applications.Services;

public interface IWinGetClient
{
    void InvalidateCache();

    Task<IReadOnlyList<PackageInfo>> GetInstalledPackagesAsync(CancellationToken cancellation = default);

    Task<PackageDetails?> LoadDetailsAsync(string id, PackageVersionKey? version = null, CancellationToken cancellation = default);

    Task<PackageInstallResult> UpgradeAsync(string id, PackageVersionKey version, bool acceptPackageAgreements = false, Action<PackageInstallProgress>? progress = null, CancellationToken cancellation = default);

    Task<PackageUninstallResult> UninstallAsync(string id, Action<PackageUninstallProgress>? progress = null, CancellationToken cancellation = default);
}
