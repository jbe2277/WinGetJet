using Autofac;
using Microsoft.UI.Xaml;
using NLog;
using NLog.Targets;
using NLog.Targets.Wrappers;
using System.Globalization;
using System.Waf.Applications;
using WinGetJet.Applications;
using WinGetJet.Applications.Controllers;
using WinGetJet.Applications.Services;
using WinGetJet.Presentation;
using WinGetJet.Presentation.Views;
using WinGetJet.WinUI.Services;
using WinGetPackageManager.Abstractions;
using WinGetPackageManager.ComInterop;

namespace WinGetJet.WinUI;

public partial class App : Application
{
    private static readonly (string loggerNamePattern, LogLevel minLevel)[] logSettings =
    [
        ("WGJ.W", LogLevel.Info),
        ("WGJ.P", LogLevel.Info),
        ("WGJ.A", LogLevel.Info),
    ];

    private IContainer? container;
    private IAppController? appController;

    public App()
    {
        LogManager.Setup().LoadConfiguration(c =>
        {
            c.Configuration.DefaultCultureInfo = CultureInfo.InvariantCulture;
            var layout = "${date:universalTime=true:format=yyyy-MM-dd HH\\:mm\\:ss.ff} [${level:format=FirstCharacter}] ${processid} ${logger} ${message} ${exception}";
            var fileTarget = c.ForTarget("fileTarget").WriteTo(new AtomicFileTarget
            {
                FileName = LogInfo.LogBaseFileName,
                Layout = layout,
                ArchiveAboveSize = 5_000_000,  // 5 MB
                MaxArchiveFiles = 2,
            }).WithAsync(AsyncTargetWrapperOverflowAction.Block);

            var traceTarget = c.ForTarget("traceTarget").WriteTo(new TraceTarget
            {
                Layout = layout,
                RawWrite = true
            }).WithAsync(AsyncTargetWrapperOverflowAction.Block);

            foreach (var (loggerNamePattern, minLevel) in logSettings)
            {
                c.ForLogger(loggerNamePattern).FilterMinLevel(minLevel).WriteTo(fileTarget).WriteTo(traceTarget);
            }
        });
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Log.Default.Info("{0} {1} is starting; OS: {2}; .NET: {3}", ApplicationInfo.ProductName, ApplicationInfo.Version, Environment.OSVersion, Environment.Version);

        var builder = new ContainerBuilder();
        builder.RegisterModule(new WinUIModule());
        builder.RegisterModule(new PresentationModule());
        builder.RegisterModule(new ApplicationsModule());

        if (Environment.GetCommandLineArgs().Contains("--UseMock=true", StringComparer.OrdinalIgnoreCase))
        {
            builder.RegisterType<MockWinGetClient>().As<IWinGetClient>().SingleInstance();
        }
        else
        {
            builder.RegisterType<PackageService>().As<IPackageService>().SingleInstance();
            builder.RegisterType<WinGetClient>().As<IWinGetClient>().SingleInstance();
        }
        container = builder.Build();

        appController = container.Resolve<IAppController>();
        appController.Initialize();
        container.Resolve<ShellWindow>().Closed += MainWindowClosed;
    }

    private void MainWindowClosed(object sender, WindowEventArgs args)
    {
        Log.Default.Info("{0} closed", ApplicationInfo.ProductName);
    }
}
