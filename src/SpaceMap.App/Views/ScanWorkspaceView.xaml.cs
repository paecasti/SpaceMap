using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SpaceMap.App.ViewModels;

namespace SpaceMap.App.Views;

public partial class ScanWorkspaceView : UserControl
{
    public ScanWorkspaceView()
    {
        InitializeComponent();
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
