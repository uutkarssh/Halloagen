using System.Windows;
using System.Windows.Controls;
using Halloagen.AI;
using Halloagen.Core;
using Halloagen.Providers;
using System.Linq;

namespace Halloagen.App;

public partial class ModelsPage : UserControl
{
    public ModelsViewModel ViewModel { get; }

    public ModelsPage()
    {
        InitializeComponent();
        ViewModel = new ModelsViewModel(App.Services);
        DataContext = ViewModel;
    }

    private void AddProvider_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ProviderEditWindow(null);
        if (dialog.ShowDialog() == true)
        {
            ViewModel.Load();
            RefreshHeader();
        }
    }

    private void EditProvider_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not ProviderCardViewModel card) return;
        var dialog = new ProviderEditWindow(card.Config);
        if (dialog.ShowDialog() == true)
        {
            App.Services.Providers.Invalidate(card.Config.Id);
            ViewModel.Load();
            RefreshHeader();
        }
    }

    private async void TestProvider_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not ProviderCardViewModel card) return;
        if (sender is Button button)
        {
            button.IsEnabled = false;
            button.Content = "Testing\u2026";
            try
            {
                var provider = App.Services.Providers.Resolve(card.Config);
                var result = await provider.ValidateConnectionAsync(CancellationToken.None);
                MessageBox.Show(result.Message, card.Config.DisplayName,
                    MessageBoxButton.OK, result.Ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Connection test failed: " + ex.Message, card.Config.DisplayName, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                button.IsEnabled = true;
                button.Content = "Test";
            }
        }
    }

    private void RemoveProvider_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not ProviderCardViewModel card) return;
        if (MessageBox.Show($"Remove provider '{card.Config.DisplayName}' and delete its stored API key?",
                "Remove provider", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        App.Services.Secrets.Delete(card.Config.ApiKeySlot);
        App.Services.Storage.Remove(card.Config.Id);
        App.Services.Providers.Invalidate(card.Config.Id);

        // Clear any role that pointed to this provider.
        var roles = App.Services.Settings.Roles;
        if (roles.Planner.ProviderId == card.Config.Id) roles.Planner = RoleAssignment.None;
        if (roles.Vision.ProviderId == card.Config.Id) roles.Vision = RoleAssignment.None;
        if (roles.Lightweight.ProviderId == card.Config.Id) roles.Lightweight = RoleAssignment.None;
        App.Services.SaveSettings();

        ViewModel.Load();
        RefreshHeader();
    }

    private static void RefreshHeader() =>
        (Application.Current.Windows.OfType<MainWindow>().FirstOrDefault())?.RefreshHeader();
}
