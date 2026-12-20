using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using UITests;

namespace WinGetJet.Tests.Views;

public class UninstallView(FrameworkAutomationElementBase element) : AutomationElement(element)
{
    public Label PublisherTextBlock => this.Find("PublisherTextBlock").AsLabel();
    public Label InstalledVersionTextBlock => this.Find("InstalledVersionTextBlock").AsLabel();

    public AutomationElement ElevationInfoBar => this.Find("ElevationInfoBar");

    public Button UninstallButton => this.Find("PrimaryButton").AsButton();
    public Button CancelButton => this.Find("CloseButton").AsButton();
}
