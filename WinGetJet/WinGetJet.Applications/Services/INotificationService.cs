namespace WinGetJet.Applications.Services;

public enum NotificationSeverity { Info, Success, Warning, Error }

public class Notification(string title, string message, NotificationSeverity severity)
{
    public string Title { get; } = title;
    public string Message { get; } = message;
    public NotificationSeverity Severity { get; } = severity;
}

internal interface INotificationService
{
    void AddNotification(Notification notification);
}
