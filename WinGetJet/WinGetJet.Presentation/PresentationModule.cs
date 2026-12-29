using Autofac;
using WinGetJet.Applications.ViewModels;
using WinGetJet.Presentation.Views;

namespace WinGetJet.Presentation;

public class PresentationModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<ShellWindow>().As<IShellView>().AsSelf().SingleInstance();
        builder.RegisterType<MainView>().As<IMainView>().AsSelf().SingleInstance();
        builder.RegisterType<UpdateDialog>().As<IUpdateView>().AsSelf();
        builder.RegisterType<UninstallDialog>().As<IUninstallView>().AsSelf();
    }
}
