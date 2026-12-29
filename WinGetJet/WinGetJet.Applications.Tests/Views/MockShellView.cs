using System.Waf.UnitTesting.Mocks;
using WinGetJet.Applications.ViewModels;

namespace WinGetJet.Applications.Tests.Views;

public class MockShellView : MockView, IShellView
{
    public object? ContentPage { get; set; }

    public void Activate() { }
}
