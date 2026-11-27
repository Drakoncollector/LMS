using System.Windows.Controls;
using LmsApp.ViewModels;

namespace LmsApp.Views;

public partial class CoursesView : UserControl
{
    public CoursesView() => InitializeComponent();

    private void TreeView_SelectedItemChanged(object sender, System.Windows.RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is CoursesViewModel vm) vm.SelectedNode = e.NewValue;
    }
}