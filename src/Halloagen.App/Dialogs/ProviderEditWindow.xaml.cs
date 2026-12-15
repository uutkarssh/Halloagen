using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Halloagen.Core;
using System.Linq;

namespace Halloagen.App;

public partial class ProviderEditWindow : Window
{
    private readonly ProviderConfig? _existing;
    private ProviderTemplate _template = ProviderCatalog.Templates[0];
    private List<string> _fetchedModels = new();

    public bool Saved { get; private set; }

    public ProviderEditWindow(ProviderConfig? existing)
    {
        InitializeComponent();
        _existing = existing;

        TemplateCombo.ItemsSource = ProviderCatalog.Templates.Select(t => t.DisplayName).ToList();

        if (existing is not null)
        {
            Title = $"Edit \u2013 {existing.DisplayName}";
            TemplateCombo.SelectedItem = ProviderCatalog.Find(existing.TemplateId)?.DisplayName ?? ProviderCatalog.Templates[0].DisplayName;
            TemplateCombo.IsEnabled = false;
            NameBox.Text = existing.DisplayName;
            UrlBox.Text = existing.BaseUrl;
            ModelCombo.Text = existing.DefaultModel;
            KeyBox.Password = ""; // existing key is only replaced when a new one is entered
        }
        else
        {
            TemplateCombo.SelectedIndex = 0;
        }
    }

    private void TemplateCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TemplateCombo.SelectedItem is not string display || _existing is not null) return;
        _template = ProviderCatalog.Templates.FirstOrDefault(t => t.DisplayName == display) ?? ProviderCatalog.Templates[0];

        NameBox.Text = _template.DisplayName;
        UrlBox.Text = _template.DefaultBaseUrl;
        _fetchedModels.Clear();
    }

    private async void FetchModels_Click(object sender, RoutedEventArgs e)
    {
        if (!SaveConfig(probe: true)) return;
        var config = BuildConfig();
        FetchModelsButton.IsEnabled = false;
        FetchModelsButton.Content = "Fetching\u2026";
        try
        {
            var provider = App.Services.Providers.Resolve(config);
            var models = await provider.ListModelsAsync(CancellationToken.None);
            _fetchedModels = models.Select(m => m.Id).ToList();
            ModelCombo.ItemsSource = _fetchedModels;
            if (_fetchedModels.Count > 0 && string.IsNullOrEmpty(ModelCombo.Text))
                ModelCombo.Text = _fetchedModels[0];
        }
        catch (Exception ex)
        {
            TestResultText.Text = ex.Message;
        }
        finally
        {
            FetchModelsButton.IsEnabled = true;
            FetchModelsButton.Content = "Fetch model list";
        }
    }

    private async void TestConnection_Click(object sender, RoutedEventArgs e)
    {
        if (!SaveConfig(probe: true)) return;
        var config = BuildConfig();
        TestButton.IsEnabled = false;
        try
        {
            var provider = App.Services.Providers.Resolve(config);
            var result = await provider.ValidateConnectionAsync(CancellationToken.None);
            TestResultText.Text = result.Message;
        }
        catch (Exception ex)
        {
            TestResultText.Text = "Test failed: " + ex.Message;
        }
        finally
        {
            TestButton.IsEnabled = true;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!SaveConfig()) return;
        Saved = true;
        DialogResult = true;
    }

    /// <summary>Validates input; with probe=true the config is only staged (not persisted) so tests can run.</summary>
    private bool SaveConfig(bool probe = false)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            MessageBox.Show(this, "The display name is required.", "Provider", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        if (string.IsNullOrWhiteSpace(UrlBox.Text) || !Uri.TryCreate(UrlBox.Text.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
        {
            MessageBox.Show(this, "The base URL must be a valid http(s) address.", "Provider", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        if (probe) return true;

        var config = BuildConfig();
        var secretSlot = config.ApiKeySlot;

        // A new key is only written when the box is non-empty; empty means "keep existing".
        if (!string.IsNullOrEmpty(KeyBox.Password))
        {
            var saveResult = App.Services.Secrets.Save(secretSlot, KeyBox.Password.Trim());
            if (!saveResult.Ok)
            {
                MessageBox.Show(this, saveResult.Error?.Message ?? "Credential Manager rejected the key.", "Provider", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
        }
        else if (_existing is null && RequiresKey(config))
        {
            MessageBox.Show(this, "Enter an API key (local providers such as Ollama can skip this).", "Provider", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        App.Services.Storage.Save(config);
        App.Services.Providers.Invalidate(config.Id);

        // First provider: become the planner automatically so chat works immediately.
        var roles = App.Services.Settings.Roles;
        if (!roles.Planner.IsConfigured && !string.IsNullOrEmpty(config.DefaultModel))
        {
            roles.Planner = new RoleAssignment(config.Id, config.DefaultModel);
            App.Services.SaveSettings();
        }
        return true;
    }

    private ProviderConfig BuildConfig()
    {
        if (_existing is not null)
            return new ProviderConfig
            {
                Id = _existing.Id,
                TemplateId = _existing.TemplateId,
                DisplayName = NameBox.Text.Trim(),
                Kind = _existing.Kind,
                BaseUrl = UrlBox.Text.Trim(),
                ApiKeySlot = _existing.ApiKeySlot,
                DefaultModel = ModelCombo.Text.Trim(),
                CreatedUtc = _existing.CreatedUtc,
                UpdatedUtc = DateTime.UtcNow,
            };

        var id = Guid.NewGuid().ToString("N");
        return new ProviderConfig
        {
            Id = id,
            TemplateId = _template.Id,
            DisplayName = NameBox.Text.Trim(),
            Kind = _template.Kind,
            BaseUrl = UrlBox.Text.Trim(),
            ApiKeySlot = "key-" + id,
            DefaultModel = ModelCombo.Text.Trim(),
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };
    }

    private static bool RequiresKey(ProviderConfig config) =>
        config.TemplateId is not ("ollama" or "lmstudio") &&
        !config.BaseUrl.Contains("//localhost", StringComparison.OrdinalIgnoreCase) &&
        !config.BaseUrl.Contains("//127.0.0.1", StringComparison.OrdinalIgnoreCase);
}
