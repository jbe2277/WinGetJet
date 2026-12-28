using NLog;

namespace WinGetJet.Applications;

internal static class Log
{
    public static Logger Default { get; } = LogManager.GetLogger("WGJ.A");
}