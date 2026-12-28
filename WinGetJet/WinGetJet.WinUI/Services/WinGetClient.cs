using WinGetPackageManager.Abstractions;
using WinGetJet.Applications.Services;

namespace WinGetJet.WinUI.Services;

internal class WinGetClient(IPackageService packageService) : IWinGetClient
{
    public void InvalidateCache() => packageService.InvalidateCache();

    public Task<IReadOnlyList<PackageInfo>> GetInstalledPackagesAsync(CancellationToken cancellation) => packageService.GetInstalledPackagesAsync(cancellation);

    public Task<PackageDetails?> LoadDetailsAsync(string id, PackageVersionKey? version, CancellationToken cancellation) => packageService.LoadDetailsAsync(id, version, cancellation);

    public Task<PackageInstallResult> UpgradeAsync(string id, PackageVersionKey version, bool acceptPackageAgreements, Action<PackageInstallProgress>? progress, CancellationToken cancellation) => packageService.UpgradeAsync(id, version, acceptPackageAgreements, progress, cancellation);

    public Task<PackageUninstallResult> UninstallAsync(string id, Action<PackageUninstallProgress>? progress, CancellationToken cancellation) => packageService.UninstallAsync(id, progress, cancellation);
}