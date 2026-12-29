using Autofac;
using WinGetJet.Applications.Services;
using WinGetJet.WinUI.Services;

namespace WinGetJet.WinUI;

public class WinUIModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<IconService>().As<IIconService>().SingleInstance();
    }
}
