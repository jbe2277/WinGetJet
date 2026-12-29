using System.ComponentModel;
using System.Waf.Applications;
using System.Waf.Foundation;
using System.Windows.Input;
using WinGetJet.Applications.Services;

namespace WinGetJet.Applications.ViewModels;

public interface IShellView : IView 
{
    object? ContentPage { get; set; }

    void Activate();
}

public class ShellViewModel : ViewModelCore<IShellView>, INotificationService
{
    private readonly DelegateCommand notificationCloseCommand;
    private readonly DelegateCommand notificationNextCommand;
    private readonly ObservableList<Notification> notifications = [];

    public ShellViewModel(IShellView view) : base(view, false)
    {
        notificationCloseCommand = new DelegateCommand(RemoveSelectedNotification, CanRemoveSelectedNotification);
        notificationNextCommand = new DelegateCommand(SelectNextNotification, CanSelectNextNotification);
    }

    public IViewModelCore? ContentViewModel { get; set => SetProperty(ref field, value); }

    public bool IsLoading { get; set => SetProperty(ref field, value); }

    public IReadOnlyObservableList<Notification> Notifications => notifications;

    public Notification? SelectedNotification { get; private set => SetProperty(ref field, value); }

    public ICommand NotificationCloseCommand => notificationCloseCommand;

    public ICommand NotificationNextCommand => notificationNextCommand;

    public event EventHandler? Closed;

    public void Activate() => ViewCore.Activate();

    public void AddNotification(Notification notification)
    {
        notifications.Add(notification);
        SelectedNotification = notification;
    }

    public void RaiseClosed() => Closed?.Invoke(this, EventArgs.Empty);

    private bool CanRemoveSelectedNotification() => SelectedNotification is not null;

    private void RemoveSelectedNotification()
    {
        var notification = SelectedNotification;
        if (notification is null) return;
        var notificationToSelect = notifications.Count == 1 ? null : notifications[(notifications.IndexOf(notification) + 1) % notifications.Count];
        notifications.Remove(notification);
        SelectedNotification = notificationToSelect;
    }

    private bool CanSelectNextNotification() => notifications.Count > 1;

    private void SelectNextNotification()
    {
        if (SelectedNotification is null) return;
        SelectedNotification = notifications[(notifications.IndexOf(SelectedNotification) + 1) % notifications.Count];
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(ContentViewModel))
        {
            ViewCore.ContentPage = ContentViewModel?.View;
            ContentViewModel?.Initialize();
        }
        if (e.PropertyName == nameof(SelectedNotification))
        {
            DelegateCommand.RaiseCanExecuteChanged(notificationNextCommand, notificationCloseCommand);
        }
    }
}
