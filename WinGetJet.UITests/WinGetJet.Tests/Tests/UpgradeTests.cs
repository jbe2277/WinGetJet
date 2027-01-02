using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.Core.Tools;
using Microsoft.Management.Deployment;
using UITests;
using WinGetJet.Tests.Views;
using Xunit;

namespace WinGetJet.Tests.Tests;

public class UpgradeTests : UITest
{
    public static bool IsGitHubActions { get; } = string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase);

    public static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact(Skip = "Runs only on GitHub Actions", SkipUnless = nameof(IsGitHubActions))]
    public async Task InstallUpgradeUninstallNotepadPlusPlus()
    {
        var screenshotCounter = 1;
        const string packageId = "Notepad++.Notepad++";

        var manager = new PackageManager();
        var package = await FindPackageAsync(manager, packageId);
        var versions = package.AvailableVersions.ToArray();
        Log.WriteLine(("Latest version:", $"{versions[0].Version}"));
        Log.WriteLine(("2nd latest version:", $"{versions[1].Version}"));

        // Verify that the package is not installed before starting the test
        package = await FindPackageAsync(manager, packageId);
        Assert.Null(package.InstalledVersion);

        var installOptions = new InstallOptions
        {
            PackageInstallMode = PackageInstallMode.Silent,
            PackageVersionId = versions[1]
        };
        var installResult = await manager.InstallPackageAsync(package, installOptions);
        Assert.Equal(InstallResultStatus.Ok, installResult.Status);        
        package = await FindPackageAsync(manager, packageId);
        var installedVersion = package.InstalledVersion;
        Assert.NotNull(installedVersion);
        Assert.Equal(versions[1].Version, installedVersion.Version);


        Launch();
        var window = GetShellWindow();
        window.SetState(WindowVisualState.Maximized);
        var mainView = window.MainView;
        var detailsView = mainView.DetailsView;

        Retry.WhileTrue(() => string.IsNullOrEmpty(detailsView.AppNameTextBlock.Text), throwOnTimeout: true);
        Thread.Sleep(1000);

        window.SearchBox.TextBox.Enter("Notepad++ Team");
        Retry.WhileFalse(() => detailsView.AppNameTextBlock.Text.StartsWith("Notepad++"), throwOnTimeout: true);
        Assert.Equal(versions[1].Version, detailsView.InstalledVersionTextBlock.Text);
        Thread.Sleep(1000);
        window.CaptureToFile(GetScreenshotFile($"{screenshotCounter++:D3}_Search"));

        detailsView.UpdateButton.Click();
        var updateView = window.FirstModalWindow().As<UpdateView>();
        Assert.Equal("Notepad++ Team", updateView.PublisherTextBlock.Text);
        Assert.Equal(versions[1].Version, updateView.InstalledVersionTextBlock.Text);
        Assert.Equal(versions[0].Version, updateView.TargetVersionTextBlock.Text);
        Assert.Equal("WinGet", updateView.SourceTextBlock.Text);
        Assert.False(updateView.ElevationInfoBar.IsOffscreen);
        Assert.True(updateView.UpdateButton.IsEnabled);
        Assert.True(updateView.CancelButton.IsEnabled);
        Capture.Screen().ToFile(GetScreenshotFile($"{screenshotCounter++:D3}_UpdateView"));

        // Start the update and cancel it right away
        updateView.UpdateButton.Click();
        Retry.WhileFalse(() => detailsView.CancelButton.IsEnabled, ignoreException: true, throwOnTimeout: true);
        detailsView.CancelButton.Click();
        var notificationBar = window.NotificationBar;
        Retry.WhileFalse(() => notificationBar.Title.Text == "Update" && notificationBar.Message.Text.Contains("was cancelled"), 
            timeout: TimeSpan.FromSeconds(10), interval: TimeSpan.FromSeconds(1), ignoreException: true, throwOnTimeout: true);
        Capture.Screen().ToFile(GetScreenshotFile($"{screenshotCounter++:D3}_UpdateCancelled"));
        Assert.Equal(versions[1].Version, detailsView.InstalledVersionTextBlock.Text);
        Retry.WhileFalse(() => detailsView.UpdateButton.IsEnabled, throwOnTimeout: true);

        // Restart the update and let it complete
        detailsView.UpdateButton.Click();
        updateView = window.FirstModalWindow().As<UpdateView>();
        Assert.Equal(versions[1].Version, updateView.InstalledVersionTextBlock.Text);
        Assert.Equal(versions[0].Version, updateView.TargetVersionTextBlock.Text);
        Assert.True(updateView.UpdateButton.IsEnabled);
        updateView.UpdateButton.Click();
        Retry.WhileFalse(() => {
            Capture.Screen().ToFile(GetScreenshotFile($"{screenshotCounter++:D3}_UpdateProgress"));
            return detailsView.UninstallButton.IsEnabled;
        }, timeout: TimeSpan.FromSeconds(10), interval: TimeSpan.FromSeconds(1), throwOnTimeout: true);

        Capture.Screen().ToFile(GetScreenshotFile($"{screenshotCounter++:D3}_UpdateCompleted"));
        Assert.Equal(versions[0].Version, detailsView.InstalledVersionTextBlock.Text);


        detailsView.UninstallButton.Click();
        var uninstallView = window.FirstModalWindow().As<UninstallView>();
        Assert.Equal("Notepad++ Team", uninstallView.PublisherTextBlock.Text);
        Assert.Equal(versions[0].Version, uninstallView.InstalledVersionTextBlock.Text);
        Assert.False(uninstallView.ElevationInfoBar.IsOffscreen);
        Assert.True(uninstallView.UninstallButton.IsEnabled);
        Assert.True(uninstallView.CancelButton.IsEnabled);
        Capture.Screen().ToFile(GetScreenshotFile($"{screenshotCounter++:D3}_UninstallView"));

        uninstallView.UninstallButton.Click();
        Retry.WhileTrue(() => {
            window.CaptureToFile(GetScreenshotFile($"{screenshotCounter++:D3}_UninstallProgress"));
            return detailsView.NoAppSelectedTextBlock.IsOffscreen;
        }, timeout: TimeSpan.FromSeconds(10), interval: TimeSpan.FromSeconds(1), ignoreException: true, throwOnTimeout: true);

        Capture.Screen().ToFile(GetScreenshotFile($"{screenshotCounter++:D3}_UninstallCompleted"));
        Thread.Sleep(1000);
        Capture.Screen().ToFile(GetScreenshotFile($"{screenshotCounter++:D3}_UninstallCompleted"));

        Assert.Equal("Uninstall", notificationBar.Title.Text);
        Assert.Equal("3/3", notificationBar.NextButtonText.Text);
        notificationBar.NextButton.Click();
        Retry.WhileFalse(() => notificationBar.Title.Text == "Update", throwOnTimeout: true);
        Assert.Equal("1/3", notificationBar.NextButtonText.Text);
        Assert.Contains("was cancelled", notificationBar.Message.Text);
        notificationBar.NextButton.Click();
        Retry.WhileFalse(() => notificationBar.NextButtonText.Text == "2/3", throwOnTimeout: true);
        Assert.Equal("Update", notificationBar.Title.Text);
        Assert.Contains("completed", notificationBar.Message.Text);
        notificationBar.NextButton.Click();
        Retry.WhileFalse(() => notificationBar.Title.Text == "Uninstall", throwOnTimeout: true);
        Assert.Equal("3/3", notificationBar.NextButtonText.Text);
        notificationBar.CloseButton.Click();
        Retry.WhileFalse(() => notificationBar.Title.Text == "Update", throwOnTimeout: true);
        Assert.Contains("was cancelled", notificationBar.Message.Text);
        notificationBar.CloseButton.Click();
        Retry.WhileFalse(() => notificationBar.Message.Text.Contains("completed"), throwOnTimeout: true);
        Assert.Equal("Update", notificationBar.Title.Text);
        notificationBar.CloseButton.Click();
        Assert.True(notificationBar.IsOffscreen);
    }

    private static async Task<CatalogPackage> FindPackageAsync(PackageManager manager, string packageId)
    {
        var options = new CreateCompositePackageCatalogOptions
        {
            CompositeSearchBehavior = CompositeSearchBehavior.AllCatalogs,
            InstalledScope = PackageInstallScope.Any
        };
        var catalogs = manager.GetPackageCatalogs();
        for (int i = 0; i < catalogs.Count; i++) options.Catalogs.Add(catalogs[i]);
        var catalogRef = await manager.CreateCompositePackageCatalog(options).ConnectAsync();
        Assert.Equal(ConnectResultStatus.Ok, catalogRef.Status);
        var catalog = catalogRef.PackageCatalog;

        var findOptions = new FindPackagesOptions { ResultLimit = 1 };
        findOptions.Selectors.Add(new PackageMatchFilter
        {
            Field = PackageMatchField.Id,
            Option = PackageFieldMatchOption.Equals,
            Value = packageId
        });
        var result = await catalog.FindPackagesAsync(findOptions);
        return result.Matches[0].CatalogPackage;
    }
}
