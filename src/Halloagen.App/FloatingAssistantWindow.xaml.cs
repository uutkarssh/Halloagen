using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Halloagen.Core;

namespace Halloagen.App;

public partial class FloatingAssistantWindow : Window
{
    private readonly ChatController _chat;
    private readonly List<System.Windows.UIElement> _tail = new();

    public FloatingAssistantWindow()
    {
        InitializeComponent();
        _chat = App.Services.Chat;

        _chat.AssistantDelta += OnAssistantDelta;
        _chat.FinalText += OnFinalText;
        _chat.Started += OnStarted;
        _chat.Finished += OnFinished;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void Hide_Click(object sender, RoutedEventArgs e) => Hide();

    private async void FloatingSend_Click(object sender, RoutedEventArgs e) => await SendAsync();

    private async void FloatingInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await SendAsync();
        }
    }

    private async Task SendAsync()
    {
        var message = FloatingInput.Text.Trim();
        if (message.Length == 0 || _chat.IsBusy) return;
        FloatingInput.Clear();
        AddBubble(message, isUser: true);
        FloatingStop.Visibility = Visibility.Visible;
        try
        {
            await _chat.SendAsync(message);
        }
        finally
        {
            FloatingStop.Visibility = Visibility.Collapsed;
        }
    }

    private void FloatingStop_Click(object sender, RoutedEventArgs e) => _chat.Cancel();

    private void OnStarted()
    {
        Run(() =>
        {
            _streaming = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Foreground = TryBrush("Brush.Text") };
            var bubble = Wrap(_streaming, TryBrush("Brush.AssistantBubble"));
            BubbleStack.Children.Add(bubble);
            _tail.Add(bubble);
            TrimTail();
            ChatScroll.ScrollToEnd();
        });
    }

    private TextBlock? _streaming;

    private void OnAssistantDelta(string delta)
    {
        Run(() =>
        {
            if (_streaming is null) return;
            _streaming.Text += delta;
            ChatScroll.ScrollToEnd();
        });
    }

    private void OnFinalText(string text)
    {
        Run(() =>
        {
            if (_streaming is not null && string.IsNullOrWhiteSpace(_streaming.Text))
                _streaming.Text = text;
            _streaming = null;
        });
    }

    private void OnFinished(bool ok, string message)
    {
        Run(() =>
        {
            if (!ok)
            {
                var warn = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = TryBrush("Brush.Warning") };
                BubbleStack.Children.Add(warn);
                _tail.Add(warn);
            }
            TrimTail();
            ChatScroll.ScrollToEnd();
        });
    }

    private void AddBubble(string text, bool isUser)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Foreground = isUser ? Brushes.White : TryBrush("Brush.Text") };
        var bubble = Wrap(block, isUser ? TryBrush("Brush.UserBubble") : TryBrush("Brush.AssistantBubble"));
        bubble.HorizontalAlignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        bubble.MaxWidth = 300;
        BubbleStack.Children.Add(bubble);
        _tail.Add(bubble);
        TrimTail();
    }

    private static Border Wrap(TextBlock block, Brush background) => new()
    {
        Background = background,
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(10, 6, 10, 6),
        Margin = new Thickness(0, 3, 0, 3),
        Child = block,
    };

    private void TrimTail()
    {
        while (_tail.Count > 30)
        {
            if (_tail[0] is System.Windows.Controls.Border border)
                BubbleStack.Children.Remove(border);
            _tail.RemoveAt(0);
        }
    }

    private static Brush TryBrush(string key)
    {
        try { return (Brush)Application.Current.FindResource(key); }
        catch { return Brushes.Gray; }
    }

    private static void Run(Action action)
    {
        if (Application.Current?.Dispatcher is { } dispatcher)
            dispatcher.Invoke(action);
        else
            action();
    }

    protected override void OnClosed(EventArgs e)
    {
        _chat.AssistantDelta -= OnAssistantDelta;
        _chat.FinalText -= OnFinalText;
        _chat.Started -= OnStarted;
        _chat.Finished -= OnFinished;
        base.OnClosed(e);
    }
}
