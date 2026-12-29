using Autofac;
using WinGetJet.Applications.Controllers;
using WinGetJet.Applications.ViewModels;

namespace WinGetJet.Applications;

public class ApplicationsModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<AppController>().As<IAppController>().SingleInstance();
        
        builder.RegisterType<ShellViewModel>().AsSelf().SingleInstance();
        builder.RegisterType<MainViewModel>().AsSelf().SingleInstance();
        builder.RegisterType<UpdateViewModel>().AsSelf();
        builder.RegisterType<UninstallViewModel>().AsSelf();        
    }
}
