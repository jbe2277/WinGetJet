namespace WinGetPackageManager.Abstractions;

public interface IPackageService
{
    /// <summary>Call after install/uninstall so cached catalog data is rebuilt.</summary>
    void InvalidateCache();

    /// <summary>Fast: local installed catalog only, no remote correlation.</summary>
    Task<IReadOnlyList<PackageInfo>> GetInstalledPackagesAsync(CancellationToken cancellation = default);

    /// <summary>Slow: correlates a single package with remote sources and fills details.</summary>
    Task<PackageDetails?> LoadDetailsAsync(string id, PackageVersionKey? version = null, CancellationToken cancellation = default);

    /// <summary>Upgrades the package to the specified version.</summary>
    Task<PackageInstallResult> UpgradeAsync(string id, PackageVersionKey version, bool acceptPackageAgreements = false, Action<PackageInstallProgress>? progress = null, CancellationToken cancellation = default);

    /// <summary>Uninstalls the package.</summary>
    Task<PackageUninstallResult> UninstallAsync(string id, Action<PackageUninstallProgress>? progress = null, CancellationToken cancellation = default);
}
