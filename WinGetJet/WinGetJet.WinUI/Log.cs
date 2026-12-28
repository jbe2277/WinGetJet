using NLog;

namespace WinGetJet.WinUI;

internal static class Log
{
    public static Logger Default { get; } = LogManager.GetLogger("WGJ.W");
}