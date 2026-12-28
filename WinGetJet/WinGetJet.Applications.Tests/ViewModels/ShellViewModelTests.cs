using System.Waf.Applications;
using System.Waf.UnitTesting;
using WinGetJet.Applications.Services;
using WinGetJet.Applications.Tests.Views;
using WinGetJet.Applications.ViewModels;

namespace WinGetJet.Applications.Tests.ViewModels;

public class ShellViewModelTests
{
    private readonly MockShellView view = new();
    private readonly ShellViewModel viewModel;

    public ShellViewModelTests()
    {
        viewModel = new ShellViewModel(view);
    }

    [Fact]
    public void InitialState()
    {
        Assert.Null(viewModel.ContentViewModel);
        Assert.False(viewModel.IsLoading);
        Assert.Empty(viewModel.Notifications);
        Assert.Null(viewModel.SelectedNotification);
        Assert.False(viewModel.NotificationCloseCommand.CanExecute(null));
        Assert.False(viewModel.NotificationNextCommand.CanExecute(null));
    }

    [Fact]
    public void IsLoadingRaisesPropertyChanged()
    {
        AssertHelper.PropertyChangedEvent(viewModel, x => x.IsLoading, () => viewModel.IsLoading = true);
        Assert.True(viewModel.IsLoading);
    }

    [Fact]
    public void SetContentViewModelUpdatesContentPageAndInitializesViewModel()
    {
        var contentViewModel = new MockViewModel();

        AssertHelper.PropertyChangedEvent(viewModel, x => x.ContentViewModel, () => viewModel.ContentViewModel = contentViewModel);
        Assert.Same(contentViewModel, viewModel.ContentViewModel);
        Assert.Same(contentViewModel.View, view.ContentPage);
        Assert.Equal(1, contentViewModel.InitializeCount);

        AssertHelper.PropertyChangedEvent(viewModel, x => x.ContentViewModel, () => viewModel.ContentViewModel = null);
        Assert.Null(view.ContentPage);
        Assert.Equal(1, contentViewModel.InitializeCount);
    }

    [Fact]
    public void AddNotificationAddsAndSelectsNotification()
    {
        var n1 = CreateNotification(1);
        var n2 = CreateNotification(2);

        AssertHelper.PropertyChangedEvent(viewModel, x => x.SelectedNotification, () => viewModel.AddNotification(n1));
        Assert.Equal([n1], viewModel.Notifications);
        Assert.Same(n1, viewModel.SelectedNotification);
        Assert.True(viewModel.NotificationCloseCommand.CanExecute(null));
        Assert.False(viewModel.NotificationNextCommand.CanExecute(null));

        AssertHelper.PropertyChangedEvent(viewModel, x => x.SelectedNotification, () => viewModel.AddNotification(n2));
        Assert.Equal([n1, n2], viewModel.Notifications);
        Assert.Same(n2, viewModel.SelectedNotification);
        Assert.True(viewModel.NotificationCloseCommand.CanExecute(null));
        Assert.True(viewModel.NotificationNextCommand.CanExecute(null));
    }

    [Fact]
    public void SelectedNotificationChangeRaisesCanExecuteChanged()
    {
        AssertHelper.CanExecuteChangedEvent(viewModel.NotificationCloseCommand, () => viewModel.AddNotification(CreateNotification(1)));
        AssertHelper.CanExecuteChangedEvent(viewModel.NotificationNextCommand, () => viewModel.AddNotification(CreateNotification(2)));
        AssertHelper.CanExecuteChangedEvent(viewModel.NotificationNextCommand, () => viewModel.NotificationCloseCommand.Execute(null));
    }

    [Fact]
    public void NotificationNextCommandSelectsNextAndWrapsAround()
    {
        var n1 = CreateNotification(1);
        var n2 = CreateNotification(2);
        var n3 = CreateNotification(2);  // Use same title and message to test that selection is based on reference equality, not value equality.
        viewModel.AddNotification(n1);
        viewModel.AddNotification(n2);
        viewModel.AddNotification(n3);

        viewModel.NotificationNextCommand.Execute(null);
        Assert.Same(n1, viewModel.SelectedNotification);

        viewModel.NotificationNextCommand.Execute(null);
        Assert.Same(n2, viewModel.SelectedNotification);

        viewModel.NotificationNextCommand.Execute(null);
        Assert.Same(n3, viewModel.SelectedNotification);

        viewModel.NotificationNextCommand.Execute(null);
        Assert.Same(n1, viewModel.SelectedNotification);
    }

    [Fact]
    public void NotificationNextCommandWithoutSelectionDoesNothing()
    {
        viewModel.NotificationNextCommand.Execute(null);
        Assert.Null(viewModel.SelectedNotification);
    }

    [Fact]
    public void NotificationCloseCommandRemovesSelectedAndSelectsNext()
    {
        var n1 = CreateNotification(1);
        var n2 = CreateNotification(2);
        var n3 = CreateNotification(3);
        viewModel.AddNotification(n1);
        viewModel.AddNotification(n2);
        viewModel.AddNotification(n3);

        viewModel.NotificationCloseCommand.Execute(null);
        Assert.Equal([n1, n2], viewModel.Notifications);
        Assert.Same(n1, viewModel.SelectedNotification);

        viewModel.NotificationCloseCommand.Execute(null);
        Assert.Equal([n2], viewModel.Notifications);
        Assert.Same(n2, viewModel.SelectedNotification);
        Assert.True(viewModel.NotificationCloseCommand.CanExecute(null));
        Assert.False(viewModel.NotificationNextCommand.CanExecute(null));
    }

    [Fact]
    public void NotificationCloseCommandOnOnlyItemClearsSelection()
    {
        viewModel.AddNotification(CreateNotification(1));
        viewModel.NotificationCloseCommand.Execute(null);

        Assert.Empty(viewModel.Notifications);
        Assert.Null(viewModel.SelectedNotification);
        Assert.False(viewModel.NotificationCloseCommand.CanExecute(null));
        Assert.False(viewModel.NotificationNextCommand.CanExecute(null));
    }

    private static Notification CreateNotification(int id) => new($"Title {id}", $"Message {id}", NotificationSeverity.Info);

    private sealed class MockViewModel : IViewModelCore
    {
        public object View { get; } = new();

        public int InitializeCount { get; private set; }

        public void Initialize() => InitializeCount++;
    }
}
