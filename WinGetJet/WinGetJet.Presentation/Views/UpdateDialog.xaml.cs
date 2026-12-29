using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinGetJet.Applications.ViewModels;

namespace WinGetJet.Presentation.Views;

public sealed partial class UpdateDialog : ContentDialog, IUpdateView
{
    public UpdateDialog()
    {
        InitializeComponent();
    }

    public UpdateViewModel ViewModel => (UpdateViewModel)DataContext;

    public async Task<bool> ShowDialogAsync(object owner)
    {
        XamlRoot = ((UIElement)owner).XamlRoot;
        return await ShowAsync() == ContentDialogResult.Primary;
    }
}
