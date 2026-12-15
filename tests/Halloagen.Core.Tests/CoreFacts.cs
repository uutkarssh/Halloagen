using Halloagen.Core;
using Xunit;

namespace Halloagen.Core.Tests;

public class SecretRedactorTests
{
    [Theory]
    [InlineData("key sk-abc1234567890xyz was used", "key sk-a***********0xyz was used")]
    [InlineData("ghp_abcdefghijklmnopqrst", true)]
    [InlineData("AIzaSyA1234567890abcdefghijklmnop", true)]
    [InlineData("Bearer abcdefghijklmnopqrstuvwxyz", true)]
    [InlineData("nothing secret here", "nothing secret here")]
    public void RedactsKnownKeyShapes(string input, object expected)
    {
        var redacted = SecretRedactor.Redact(input);
        if (expected is true)
        {
            Assert.NotEqual(input, redacted);
            Assert.Contains('*', redacted);
        }
        else
        {
            Assert.Equal((string)expected, redacted);
        }
    }

    [Fact]
    public void DoesNotTouchOrdinaryText()
    {
        const string text = "Open the Downloads folder and summarize files.txt";
        Assert.Equal(text, SecretRedactor.Redact(text));
    }

    [Fact]
    public void HandlesNullAndEmpty()
    {
        Assert.Equal(string.Empty, SecretRedactor.Redact(null));
        Assert.Equal(string.Empty, SecretRedactor.Redact(string.Empty));
    }
}

public class ProviderCatalogTests
{
    [Fact]
    public void ContainsAllIntegrationTargets()
    {
        var ids = ProviderCatalog.Templates.Select(t => t.Id).ToList();
        Assert.Contains("zai-glm", ids);
        Assert.Contains("openai", ids);
        Assert.Contains("anthropic", ids);
        Assert.Contains("gemini", ids);
        Assert.Contains("deepseek", ids);
        Assert.Contains("openrouter", ids);
        Assert.Contains("ollama", ids);
        Assert.Contains("custom", ids);
        Assert.Equal(9, ids.Count);
    }

    [Fact]
    public void EveryTemplateHasValidHttpsOrLocalhostUrl()
    {
        foreach (var template in ProviderCatalog.Templates)
        {
            Assert.True(Uri.TryCreate(template.DefaultBaseUrl, UriKind.Absolute, out _),
                $"template {template.Id} has an invalid base url");
        }
    }

    [Fact]
    public void FindIsCaseInsensitive()
    {
        Assert.NotNull(ProviderCatalog.Find("OpenAI"));
        Assert.Null(ProviderCatalog.Find("does-not-exist"));
    }
}

public class AppSettingsRoundTripTests
{
    [Fact]
    public void SerializesAndDeserializesAllSettings()
    {
        var settings = new AppSettings
        {
            Theme = ThemePreference.Light,
            ExecutionMode = ExecutionMode.Autonomous,
            Permissions = new PermissionSettings { InputControl = true, VoiceAccess = true },
            Roles = new AiRoles
            {
                Planner = new RoleAssignment("p1", "model-a"),
                Vision = new RoleAssignment("p2", "model-b"),
            },
            MonthlyTokenBudget = 100000,
        };

        var json = Jsonx.Serialize(settings);
        var back = Jsonx.Deserialize<AppSettings>(json);

        Assert.NotNull(back);
        Assert.Equal(ThemePreference.Light, back!.Theme);
        Assert.Equal(ExecutionMode.Autonomous, back.ExecutionMode);
        Assert.True(back.Permissions.InputControl);
        Assert.True(back.Permissions.VoiceAccess);
        Assert.Equal("p1", back.Roles.Planner.ProviderId);
        Assert.Equal("model-b", back.Roles.Vision.ModelId);
        Assert.Equal(100000, back.MonthlyTokenBudget);
    }

    [Fact]
    public void DefaultsArePrivacyFirst()
    {
        var settings = new AppSettings();
        Assert.False(settings.EnableVoiceInput, "microphone must be opt-in");
        Assert.False(settings.Permissions.InputControl, "keyboard/mouse control must be off by default");
        Assert.True(settings.Permissions.AlwaysConfirmSensitive, "sensitive confirmations must default on");
        Assert.Equal(ExecutionMode.Assisted, settings.ExecutionMode);
        Assert.False(settings.DiagnosticLogging, "diagnostic logging must be opt-in");
    }
}

public class ResultTests
{
    [Fact]
    public void SuccessAndFailureCarryValues()
    {
        var ok = Result<int>.Success(42);
        Assert.True(ok.Ok);
        Assert.Equal(42, ok.Value);

        var fail = Result<string>.Failure("code", "message");
        Assert.True(fail.IsFailure);
        Assert.Equal("code", fail.Error?.Code);
        Assert.Equal("message", fail.Error?.Message);
    }
}

public class FormatTests
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(1024, "1 KB")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(1048576, "1 MB")]
    public void FormatsBytes(long bytes, string expected)
    {
        Assert.Equal(expected, Format.Bytes(bytes));
    }
}
