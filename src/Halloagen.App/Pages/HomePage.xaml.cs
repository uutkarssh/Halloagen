using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Halloagen.App;

public partial class HomePage : UserControl
{
    public ChatViewModel ViewModel { get; }

    public HomePage()
    {
        InitializeComponent();
        ViewModel = new ChatViewModel(App.Services.Chat, App.Services);
        DataContext = ViewModel;

        if (ViewModel.Bubbles is INotifyCollectionChanged collection)
            collection.CollectionChanged += (_, _) => AutoScroll();
    }

    private void AutoScroll()
    {
        Dispatcher.BeginInvoke(() =>
        {
            ChatScroll.ScrollToEnd();
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    private void InputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers != ModifierKeys.Shift)
        {
            e.Handled = true;
            if (!ViewModel.IsBusy && ViewModel.SendCommand.CanExecute(null))
                ViewModel.SendCommand.Execute(null);
        }
    }

    private void QuickAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string prompt } && !ViewModel.IsBusy)
        {
            ViewModel.Input = prompt;
            if (ViewModel.SendCommand.CanExecute(null))
                ViewModel.SendCommand.Execute(null);
        }
    }
}
