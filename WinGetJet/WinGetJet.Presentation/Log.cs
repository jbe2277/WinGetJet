using NLog;

namespace WinGetJet.Presentation;

internal static class Log
{
    public static Logger Default { get; } = LogManager.GetLogger("WGJ.P");
}