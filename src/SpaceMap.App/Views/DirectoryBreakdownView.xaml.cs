using System.Windows.Controls;
using System.Windows.Input;
using SpaceMap.App.ViewModels;
using SpaceMap.Core.Application.Navigation;
using SpaceMap.Core.Domain;

namespace SpaceMap.App.Views;

public partial class DirectoryBreakdownView : UserControl
{
    public DirectoryBreakdownView()
    {
        InitializeComponent();
    }

    private void RevealSelection(object sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid { SelectedItem: ListChildItem item } grid)
        {
            grid.ScrollIntoView(item);
        }
    }

    private void OpenDirectory(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left &&
            sender is DataGridRow { Item: ListChildItem { Kind: NodeKind.Directory } folder } &&
            DataContext is MainWindowViewModel vm && vm.NavigateCommand.CanExecute(folder.Path))
        {
            e.Handled = true;
            vm.NavigateCommand.Execute(folder.Path);
        }
    }
}
