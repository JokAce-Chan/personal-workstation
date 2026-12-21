using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PersonalWorkstation.ViewModels;

namespace PersonalWorkstation.Views;

public partial class PlanTasksView : UserControl
{
    public PlanTasksView()
    {
        InitializeComponent();
    }

    private void NewTask_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (DataContext is MainViewModel vm) vm.AddTaskCommand.Execute(null);
        e.Handled = true;
    }
}
