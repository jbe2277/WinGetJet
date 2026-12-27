using Microsoft.Management.Deployment;
using System.Runtime.InteropServices;
using Windows.System;

namespace WinGetPackageManager.ComInterop;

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

public enum PackageElevation { Unknown, Required, Prohibited, ElevatesSelf }

public record PackageInstallRequirements(PackageInstallerType InstallerType, ProcessorArchitecture Architecture, PackageInstallerScope Scope, ElevationRequirement Elevation, bool IsInstallerAvailable)
{
    public bool IsElevationRequired => Elevation is ElevationRequirement.ElevationRequired or ElevationRequirement.ElevatesSelf
        || (Elevation is ElevationRequirement.Unknown && Scope is PackageInstallerScope.System);
}

public enum PackageVersionKind { Installed, DefaultInstall, Available }
public record PackageVersionKey(PackageVersionKind Kind, string? Version = null);

public record PackageInstallResult(InstallResultStatus Status, Exception? Exception, uint ErrorCode, bool IsRebootRequired);

public record PackageUninstallResult(UninstallResultStatus Status, Exception? Exception, uint ErrorCode, bool IsRebootRequired);


public class PackageService
{
    private readonly Lazy<Task<PackageManager>> packageManager = new(() => Task.Run(() => new PackageManager()));
    private Lazy<Task<PackageCatalog>> compositeCatalog;

    public PackageService()
    {
        compositeCatalog = new(GetCompositeCatalogAsync);
    }

    /// <summary>Call after install/uninstall so cached catalog data is rebuilt.</summary>
    public void InvalidateCache() => compositeCatalog = new(GetCompositeCatalogAsync);

    /// <summary>Fast: local installed catalog only, no remote correlation.</summary>
    public async Task<IReadOnlyList<PackageInfo>> GetInstalledPackagesAsync(CancellationToken cancellation = default)
    {
        var manager = await packageManager.Value.ConfigureAwait(false);
        var catalogRef = manager.GetLocalPackageCatalog(LocalPackageCatalog.InstalledPackages);
        var connectResult = await catalogRef.ConnectAsync().AsTask(cancellation).ConfigureAwait(false);
        if (connectResult.Status != ConnectResultStatus.Ok)
            throw new InvalidOperationException($"Failed to connect to local catalog: {connectResult.Status}");

        var findResult = await connectResult.PackageCatalog.FindPackagesAsync(new FindPackagesOptions()).AsTask(cancellation).ConfigureAwait(false);
        if (findResult.Status != FindPackagesResultStatus.Ok)
            throw new InvalidOperationException($"Failed to find packages: {findResult.Status}");

        var matches = findResult.Matches;
        var results = new PackageInfo[matches.Count];
        for (int i = 0; i < matches.Count; i++)
        {
            var package = matches[i].CatalogPackage;
            results[i] = new PackageInfo(package.Id, package.Name, package.InstalledVersion?.ProductCodes.ToArray() ?? [], package.InstalledVersion?.Version);
        }
        return results;
    }

    /// <summary>Slow: correlates a single package with remote sources and fills details.</summary>
    public async Task<PackageDetails?> LoadDetailsAsync(string id, PackageVersionKey? version = null, CancellationToken cancellation = default)
    {
        var package = await FindPackageAsync(id, cancellation).ConfigureAwait(false);
        if (package is null) return null;

        version ??= new(PackageVersionKind.DefaultInstall);
        var availableVersionsRaw = package.AvailableVersions.ToArray();
        var packageVersion = version.Kind switch
        {
            PackageVersionKind.Installed => package.InstalledVersion,
            PackageVersionKind.DefaultInstall => package.DefaultInstallVersion,
            PackageVersionKind.Available => package.GetPackageVersionInfo(availableVersionsRaw.First(x => x.Version == version.Version)),
            _ => throw new NotSupportedException($"Unsupported version kind: {version.Kind}")
        };
        var availableVersions = availableVersionsRaw.Select(v => new PackageVersionKey(PackageVersionKind.Available, v?.Version));
        if (package.DefaultInstallVersion is not null) availableVersions = availableVersions.Prepend(new(PackageVersionKind.DefaultInstall, package.DefaultInstallVersion.Version));
        if (package.InstalledVersion is not null) availableVersions = availableVersions.Prepend(new(PackageVersionKind.Installed, package.InstalledVersion.Version));

        CatalogPackageMetadata? metadata = null;
        try
        {
            metadata = (packageVersion ?? package.InstalledVersion)?.GetCatalogPackageMetadata();
        }
        catch (COMException)
        {
            // Some package sources don't implement IPackageVersionInfo4
        }
        PackageInstallerInfo? installer = null;
        try { installer = packageVersion?.GetApplicableInstaller(new InstallOptions()); }
        catch (COMException) { }

        var installerType = installer?.InstallerType ?? PackageInstallerType.Unknown;
        if (installerType is PackageInstallerType.Zip) installerType = installer!.NestedInstallerType;
        var installRequirements = new PackageInstallRequirements(
            InstallerType: installerType,
            Architecture: installer?.Architecture ?? ProcessorArchitecture.Unknown,
            Scope: installer?.Scope ?? PackageInstallerScope.Unknown,
            Elevation: installer?.ElevationRequirement ?? ElevationRequirement.Unknown,
            IsInstallerAvailable: installer is not null);

        var iconUrl = metadata?.Icons.ToArray().FirstOrDefault(x => !string.IsNullOrEmpty(x.Url))?.Url;

        return new PackageDetails(id, package.Id,
            AvailableVersions: availableVersions.ToArray(),
            IsUpdateAvailable: package.IsUpdateAvailable,
            VersionDetails: new PackageVersionDetails(version,
                Source: packageVersion?.PackageCatalog?.Info?.Name,
                Publisher: new(metadata?.Publisher, ToUri(metadata?.PublisherUrl)),
                Author: metadata?.Author,
                Description: metadata?.Description,
                PackageUrl: ToUri(metadata?.PackageUrl),
                PrivacyUrl: ToUri(metadata?.PrivacyUrl),
                License: new(metadata?.License, ToUri(metadata?.LicenseUrl)),
                IconUrl: ToUri(iconUrl),
                PublisherSupportUrl: ToUri(metadata?.PublisherSupportUrl),
                Copyright: metadata?.Copyright,
                ReleaseNotes: new(metadata?.ReleaseNotes, ToUri(metadata?.ReleaseNotesUrl)),
                Documentations: metadata?.Documentations.ToArray().Select(d => new PackageTextLink(d.DocumentLabel, ToUri(d.DocumentUrl))).ToArray() ?? [],
                Tags: metadata?.Tags.ToArray() ?? [],
                Agreements: metadata?.Agreements.ToArray().Select(a => new PackageAgreement(a.Label, a.Text, ToUri(a.Url))).ToArray() ?? [],
                InstallRequirements: installRequirements));
    }

    /// <summary>Upgrades the package to the specified version.</summary>
    public async Task<PackageInstallResult> UpgradeAsync(string id, PackageVersionKey version, bool acceptPackageAgreements = false, Action<InstallProgress>? progress = null, CancellationToken cancellation = default)
    {
        var manager = await packageManager.Value.ConfigureAwait(false);
        var package = await FindPackageAsync(id, cancellation).ConfigureAwait(false) ?? throw new InvalidOperationException($"Package not found: {id}");
        var options = new InstallOptions
        {
            PackageInstallMode = PackageInstallMode.Silent,
            AcceptPackageAgreements = acceptPackageAgreements,
        };
        if (version.Version is not null)
            options.PackageVersionId = package.AvailableVersions.ToArray().First(x => x.Version == version.Version);
        var operation = manager.UpgradePackageAsync(package, options);
        if (progress is not null) operation.Progress = (_, p) => progress(p);
        var result = await operation.AsTask(cancellation).ConfigureAwait(false);
        return new PackageInstallResult(result.Status, result.ExtendedErrorCode, result.InstallerErrorCode, result.RebootRequired);
    }

    /// <summary>Uninstalls the package.</summary>
    public async Task<PackageUninstallResult> UninstallAsync(string id, Action<UninstallProgress>? progress = null, CancellationToken cancellation = default)
    {
        var manager = await packageManager.Value.ConfigureAwait(false);
        var package = await FindPackageAsync(id, cancellation).ConfigureAwait(false) ?? throw new InvalidOperationException($"Package not found: {id}");
        var options = new UninstallOptions
        {
            PackageUninstallMode = PackageUninstallMode.Silent,
        };
        var operation = manager.UninstallPackageAsync(package, options);
        if (progress is not null) operation.Progress = (_, p) => progress(p);
        var result = await operation.AsTask(cancellation).ConfigureAwait(false);
        return new PackageUninstallResult(result.Status, result.ExtendedErrorCode, result.UninstallerErrorCode, result.RebootRequired);
    }

    private static Uri? ToUri(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri : null;

    private async Task<PackageCatalog> GetCompositeCatalogAsync()
    {
        var options = new CreateCompositePackageCatalogOptions
        {
            CompositeSearchBehavior = CompositeSearchBehavior.LocalCatalogs,
            InstalledScope = PackageInstallScope.Any
        };
        var manager = await packageManager.Value.ConfigureAwait(false);
        var catalogs = manager.GetPackageCatalogs();
        for (int i = 0; i < catalogs.Count; i++)
            options.Catalogs.Add(catalogs[i]);

        var connect = await manager.CreateCompositePackageCatalog(options).ConnectAsync().AsTask().ConfigureAwait(false);
        if (connect.Status != ConnectResultStatus.Ok)
            throw new InvalidOperationException($"Failed to connect to composite catalog: {connect.Status}");

        return connect.PackageCatalog;
    }

    private async Task<CatalogPackage?> FindPackageAsync(string id, CancellationToken cancellation)
    {
        var catalog = await compositeCatalog.Value.ConfigureAwait(false);
        var options = new FindPackagesOptions { ResultLimit = 1 };
        options.Selectors.Add(new PackageMatchFilter
        {
            Field = PackageMatchField.Id,
            Option = PackageFieldMatchOption.Equals,
            Value = id
        });
        var result = await catalog.FindPackagesAsync(options).AsTask(cancellation).ConfigureAwait(false);
        if (result.Status != FindPackagesResultStatus.Ok || result.Matches.Count == 0) return null;
        return result.Matches[0].CatalogPackage;
    }
}
