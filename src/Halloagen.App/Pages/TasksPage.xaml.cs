using System.Windows.Controls;

namespace Halloagen.App;

public partial class TasksPage : UserControl
{
    public TasksViewModel ViewModel { get; }

    public TasksPage()
    {
        InitializeComponent();
        ViewModel = new TasksViewModel(App.Services.Chat, App.Services);
        DataContext = ViewModel;
        ViewModel.LoadHistory();
    }
}
