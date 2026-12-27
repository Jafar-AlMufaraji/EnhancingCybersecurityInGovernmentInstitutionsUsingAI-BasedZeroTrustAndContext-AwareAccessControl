using AI_ZT_G.UI.ViewModels;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AI_ZT_G.UI.Views;

public partial class DocumentsView : UserControl
{
    public DocumentsView() => InitializeComponent();

    // Code-behind bridge: IStorageProvider lives on the Window, not on the VM.
    // The VM's command accepts IStorageProvider? and we pass it here.
    private void OnUploadClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not DocumentsViewModel vm) return;
        var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null) return;
        vm.PickFileCommand.Execute(storage);
    }
}
