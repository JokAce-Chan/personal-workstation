using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PersonalWorkstation.Models;
using PersonalWorkstation.ViewModels;

namespace PersonalWorkstation.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
    }

    private void Reminder_Click(object sender, MouseButtonEventArgs e)
    {
        // 提醒条点击跳到今日计划（汇总入口）
        (DataContext as MainViewModel)?.SelectByKey("plan");
    }

    private void Card_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border border || border.DataContext is not HomeCardVm card) return;
        if (string.IsNullOrEmpty(card.TargetModule)) return;
        (DataContext as MainViewModel)?.SelectByKey(card.TargetModule);
    }

    private void Note_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (DataContext is MainViewModel vm) vm.AddNoteCommand.Execute(null);
        e.Handled = true;
    }
}
