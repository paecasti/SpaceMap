using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SpaceMap.App.ViewModels;
using SpaceMap.Core.Application.Navigation;
using SpaceMap.Core.Domain;

namespace SpaceMap.App.Views;

public partial class ScanWorkspaceView : UserControl
{
    public ScanWorkspaceView()
    {
        InitializeComponent();
    }

    private void ResizeTile(object sender, SizeChangedEventArgs e)
    {
        // Preserve proportional areas even when the label only fits in a tooltip.
        if (sender is Button { Content: StackPanel label })
        {
            label.Visibility = e.NewSize.Width >= 80 && e.NewSize.Height >= 56
                ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void ActivateTile(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ListChildItem item } ||
            DataContext is not MainWindowViewModel vm || vm.HasActiveScan)
        {
            return;
        }

        if (item.Kind == NodeKind.Directory)
        {
            vm.NavigateCommand.Execute(item.Path);
        }
        else
        {
            vm.Results.SelectedItem = item;
        }
    }

    private void BrowseFolder(object sender, RoutedEventArgs e)
    {
        var workspace = ((MainWindowViewModel)DataContext).ScanWorkspace;
        var picker = new OpenFolderDialog { Title = "Choose a folder to scan" };
        if (Directory.Exists(workspace.ScopePath))
        {
            picker.InitialDirectory = workspace.ScopePath;
        }
        if (picker.ShowDialog(Window.GetWindow(this)) == true)
        {
            workspace.ScopePath = picker.FolderName;
        }
    }
}
