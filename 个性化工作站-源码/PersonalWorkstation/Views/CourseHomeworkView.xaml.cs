using System.Windows;
using System.Windows.Controls;
using PersonalWorkstation.Models;
using PersonalWorkstation.ViewModels;

namespace PersonalWorkstation.Views;

public partial class CourseHomeworkView : UserControl
{
    public CourseHomeworkView() => InitializeComponent();

    private void Status_Changed(object sender, SelectionChangedEventArgs e)
    {
        // 数据绑定初始化时 RemovedItems 为空，跳过，避免渲染期改动集合导致列表清空
        if (e.RemovedItems.Count == 0) return;
        if (sender is not ComboBox cb || cb.SelectedItem is not KeyValuePair<string, string> kv) return;
        if (cb.DataContext is not Homework hw) return;
        if (DataContext is MainViewModel vm)
            vm.SetHomeworkStatusCommand.Execute(new object[] { hw, kv.Value });
    }
}
