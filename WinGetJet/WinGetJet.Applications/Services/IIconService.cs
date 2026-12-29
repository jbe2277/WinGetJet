using WinGetJet.Applications.Models;

namespace WinGetJet.Applications.Services;

public interface IIconService
{
    Task<object?> ResolveIconAsync(AppModel appModel);
}
