namespace WinGetJet.Applications.Services;

public enum NotificationSeverity { Info, Success, Warning, Error }

public record Notification(string Title, string Message, NotificationSeverity Severity);

internal interface INotificationService
{
    void AddNotification(Notification notification);
}
