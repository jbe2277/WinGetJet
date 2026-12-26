using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using UITests;
using WinGetJet.Tests.Controls;

namespace WinGetJet.Tests.Views;

public class ShellWindow(FrameworkAutomationElementBase element) : Window(element)
{
    public MainView MainView => this.Find("MainView").As<MainView>();

    public AutoSuggestBox SearchBox => this.Find("SearchBox").As<AutoSuggestBox>();

    public NotificationBar NotificationBar => this.Find("NotificationBar").As<NotificationBar>();

    public void SetState(WindowVisualState state) => Patterns.Window.Pattern.SetWindowVisualState(state);
}

public class NotificationBar(FrameworkAutomationElementBase element) : AutomationElement(element)
{
    public Label Title => this.Find("Title").AsLabel();

    public Label Message => this.Find("Message").AsLabel();

    public Button NextButton => this.Find("NextButton").AsButton();

    public Label NextButtonText => this.Find("NextButtonText").AsLabel();

    public Button CloseButton => this.Find("CloseButton").AsButton();
}