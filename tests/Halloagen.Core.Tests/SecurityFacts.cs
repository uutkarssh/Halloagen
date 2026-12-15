using Halloagen.Core;
using Halloagen.Security;
using Xunit;

namespace Halloagen.Core.Tests;

public class PermissionServiceTests
{
    private static PermissionService Service(ExecutionMode mode, Action<PermissionSettings>? mutate = null)
    {
        var settings = new AppSettings { ExecutionMode = mode };
        mutate?.Invoke(settings.Permissions);
        return new PermissionService(() => settings);
    }

    [Fact]
    public void ObserveModeAllowsOnlyLowRiskScreenTools()
    {
        var service = Service(ExecutionMode.Observe);
        Assert.Equal(PermissionOutcome.Allowed, service.Evaluate(PermissionCategory.Screen, ToolRisk.Low, "screen.capture").Outcome);
        Assert.Equal(PermissionOutcome.Denied, service.Evaluate(PermissionCategory.Screen, ToolRisk.Medium, "screen action").Outcome);
        Assert.Equal(PermissionOutcome.Denied, service.Evaluate(PermissionCategory.FileSystem, ToolRisk.Low, "files.search").Outcome);
        Assert.Equal(PermissionOutcome.Denied, service.Evaluate(PermissionCategory.Input, ToolRisk.Medium, "keyboard.type").Outcome);
    }

    [Theory]
    [InlineData(PermissionCategory.Input, ToolRisk.Medium)]
    [InlineData(PermissionCategory.FileSystem, ToolRisk.Destructive)]
    [InlineData(PermissionCategory.Browser, ToolRisk.Medium)]
    public void AssistedModeRequiresApprovalForRiskyActions(PermissionCategory category, ToolRisk risk)
    {
        var service = Service(ExecutionMode.Assisted, p => { p.InputControl = true; p.FileSystemAccess = true; p.BrowserAccess = true; });
        var decision = service.Evaluate(category, risk, "tool");
        Assert.Equal(PermissionOutcome.RequiresApproval, decision.Outcome);
        Assert.NotEmpty(decision.Reason);
    }

    [Fact]
    public void AssistedModeAllowsLowRiskEnabledCategories()
    {
        var service = Service(ExecutionMode.Assisted);
        Assert.Equal(PermissionOutcome.Allowed, service.Evaluate(PermissionCategory.Screen, ToolRisk.Low, "windows.list").Outcome);
        Assert.Equal(PermissionOutcome.Allowed, service.Evaluate(PermissionCategory.FileSystem, ToolRisk.Low, "files.search").Outcome);
    }

    [Fact]
    public void AutonomousModeStillAsksForDestructiveActions()
    {
        var service = Service(ExecutionMode.Autonomous);
        Assert.Equal(PermissionOutcome.Allowed, service.Evaluate(PermissionCategory.FileSystem, ToolRisk.Medium, "files.move").Outcome);
        Assert.Equal(PermissionOutcome.RequiresApproval, service.Evaluate(PermissionCategory.FileSystem, ToolRisk.Destructive, "files.delete").Outcome);
        Assert.Equal(PermissionOutcome.RequiresApproval, service.Evaluate(PermissionCategory.Sensitive, ToolRisk.Sensitive, "irreversible").Outcome);
    }

    [Fact]
    public void DisabledCategoryIsDeniedInEveryMode()
    {
        foreach (var mode in new[] { ExecutionMode.Assisted, ExecutionMode.Autonomous })
        {
            var service = Service(mode, p => p.InputControl = false);
            Assert.Equal(PermissionOutcome.Denied, service.Evaluate(PermissionCategory.Input, ToolRisk.Low, "keyboard").Outcome);
        }
    }

    [Fact]
    public void DenialContainsActionableReason()
    {
        var service = Service(ExecutionMode.Assisted, p => p.FileSystemAccess = false);
        var decision = service.Evaluate(PermissionCategory.FileSystem, ToolRisk.Low, "files.search");
        Assert.Equal(PermissionOutcome.Denied, decision.Outcome);
        Assert.Contains("Permissions page", decision.Reason);
    }
}

public class InMemorySecretStoreTests
{
    [Fact]
    public void SaveLoadDeleteRoundTrip()
    {
        var store = new InMemorySecretStore();
        Assert.True(store.Save("slot-a", "secret-value").Ok);

        Assert.Equal("secret-value", store.Load("slot-a"));
        Assert.True(store.Exists("slot-a"));

        store.Delete("slot-a");
        Assert.Null(store.Load("slot-a"));
    }

    [Fact]
    public void RejectsEmptyValues()
    {
        var store = new InMemorySecretStore();
        Assert.True(store.Save("", "x").IsFailure);
        Assert.True(store.Save("slot", "").IsFailure);
    }
}
