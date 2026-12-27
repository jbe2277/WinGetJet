namespace WinGetPackageManager.Abstractions;

public record PackageInfo(string Id, string Name, IReadOnlyList<string> ProductCodes, string? InstalledVersion);

public record PackageDetails(string Id, string RemoteId, IReadOnlyList<PackageVersionKey> AvailableVersions, bool IsUpdateAvailable,
    PackageVersionDetails VersionDetails);

public record PackageVersionDetails(PackageVersionKey Version, string? Source,
    PackageTextLink Publisher, string? Author, string? Description, Uri? PackageUrl, Uri? PrivacyUrl, PackageTextLink License, Uri? IconUrl,
    Uri? PublisherSupportUrl, string? Copyright, PackageTextLink ReleaseNotes,
    IReadOnlyList<PackageTextLink> Documentations, IReadOnlyList<string> Tags, IReadOnlyList<PackageAgreement> Agreements,
    PackageInstallRequirements InstallRequirements);

public record PackageTextLink(string? Text, Uri? Url);

public record PackageAgreement(string? Label, string? Text, Uri? Url);

public enum InstallerType { Unknown, Inno, Wix, Msi, Nullsoft, Zip, Msix, Exe, Burn, MSStore, Portable, Font }

public enum InstallerArchitecture { Unknown, X86, X64, Arm, Arm64, X86OnArm64, Neutral }

public enum InstallerScope { Unknown, User, System }

public enum PackageElevation { Unknown, Required, Prohibited, ElevatesSelf }

public record PackageInstallRequirements(InstallerType InstallerType, InstallerArchitecture Architecture, InstallerScope Scope, PackageElevation Elevation, bool IsInstallerAvailable)
{
    public bool IsElevationRequired => Elevation is PackageElevation.Required or PackageElevation.ElevatesSelf
        || (Elevation is PackageElevation.Unknown && Scope is InstallerScope.System);
}

public enum PackageVersionKind { Installed, DefaultInstall, Available }

public record PackageVersionKey(PackageVersionKind Kind, string? Version = null);

public enum PackageInstallStatus { Ok, BlockedByPolicy, CatalogError, InternalError, InvalidOptions, DownloadError, InstallError, ManifestError, NoApplicableInstallers, NoApplicableUpgrade, PackageAgreementsNotAccepted }

public record PackageInstallResult(PackageInstallStatus Status, Exception? Exception, uint ErrorCode, bool IsRebootRequired);

public enum PackageInstallState { Queued, Downloading, Installing, PostInstall, Finished }

public record PackageInstallProgress(PackageInstallState State, ulong BytesDownloaded, ulong BytesRequired, double DownloadProgress, double InstallationProgress);

public enum PackageUninstallStatus { Ok, BlockedByPolicy, CatalogError, InternalError, InvalidOptions, UninstallError, ManifestError }

public record PackageUninstallResult(PackageUninstallStatus Status, Exception? Exception, uint ErrorCode, bool IsRebootRequired);

public enum PackageUninstallState { Queued, Uninstalling, PostUninstall, Finished }

public record PackageUninstallProgress(PackageUninstallState State, double UninstallationProgress);
