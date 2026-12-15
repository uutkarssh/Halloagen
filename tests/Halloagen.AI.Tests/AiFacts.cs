using Halloagen.AI;
using Halloagen.Core;
using Xunit;

namespace Halloagen.AI.Tests;

public class CapabilityHeuristicsTests
{
    [Theory]
    [InlineData("gpt-4o", true, true)]
    [InlineData("gpt-4o-mini", true, true)]
    [InlineData("claude-3-5-sonnet-latest", true, true)]
    [InlineData("gemini-2.0-flash", true, true)]
    [InlineData("glm-4v", true, true)]
    [InlineData("gpt-3.5-turbo", false, false)]
    public void DetectsKnownModelFamilies(string model, bool vision, bool tools)
    {
        var caps = CapabilityHeuristics.Detect(ProviderKind.OpenAiCompatible, model);
        Assert.Equal(vision, caps.Vision);
        Assert.Equal(tools, caps.Tools);
    }

    [Fact]
    public void UnknownModelsAreConservative()
    {
        var caps = CapabilityHeuristics.Detect(ProviderKind.OpenAiCompatible, "some-internal-model");
        Assert.False(caps.Vision);
        Assert.False(caps.Tools);
        Assert.True(caps.Streaming);
        Assert.NotEmpty(caps.Notes);
    }
}

public class ModelRouterTests
{
    private static readonly ProviderConfig Cfg = new()
    {
        Id = "p1",
        TemplateId = "openai",
        DisplayName = "Test",
        Kind = ProviderKind.OpenAiCompatible,
        BaseUrl = "https://example/v1",
        ApiKeySlot = "slot",
        CreatedUtc = DateTime.UtcNow,
        UpdatedUtc = DateTime.UtcNow,
    };

    private static ModelRouter Router(AiRoles roles, Func<ProviderConfig, IAIProvider>? factory = null, IReadOnlyList<ProviderConfig>? configs = null) =>
        new(
            () => configs ?? new[] { Cfg },
            factory ?? (_ => new FakeProvider("gpt-x", new ModelCapabilities { Tools = true, Vision = true })),
            () => roles);

    [Fact]
    public void UnconfiguredPlannerFailsWithActionableMessage()
    {
        var router = Router(new AiRoles());
        var result = router.Resolve(ModelRole.Planner);
        Assert.True(result.IsFailure);
        Assert.Contains("Models page", result.Error!.Message);
    }

    [Fact]
    public void ConfiguredPlannerResolves()
    {
        var roles = new AiRoles { Planner = new RoleAssignment("p1", "gpt-x") };
        var result = Router(roles).Resolve(ModelRole.Planner);
        Assert.True(result.Ok);
        Assert.Equal("gpt-x", result.Value!.ModelId);
    }

    [Fact]
    public void VisionFallsBackNowhereAndReportsMissingVisionModel()
    {
        var roles = new AiRoles { Planner = new RoleAssignment("p1", "gpt-x") };
        var result = Router(roles).Resolve(ModelRole.Vision);
        Assert.True(result.IsFailure);
        Assert.Equal("no-vision-model", result.Error!.Code);
    }

    [Fact]
    public void ConfiguredVisionResolvesIndependently()
    {
        var roles = new AiRoles
        {
            Planner = new RoleAssignment("p1", "gpt-x"),
            Vision = new RoleAssignment("p1", "gpt-4o"),
        };
        var result = Router(roles).Resolve(ModelRole.Vision);
        Assert.True(result.Ok);
        Assert.Equal("gpt-4o", result.Value!.ModelId);
    }

    [Fact]
    public void AutoRouteUsesLightweightOnlyForShortNonTaskQuestions()
    {
        var roles = new AiRoles
        {
            Planner = new RoleAssignment("p1", "gpt-big"),
            Lightweight = new RoleAssignment("p1", "gpt-small"),
            AutoRoute = true,
        };
        var router = Router(roles);

        var shortQuestion = router.Resolve(ModelRole.Planner, "What is 2+2?");
        Assert.Equal("gpt-small", shortQuestion.Value!.ModelId);

        var taskLike = router.Resolve(ModelRole.Planner, "Open my Downloads folder and find the PDF with my school timetable, then summarize it");
        Assert.Equal("gpt-big", taskLike.Value!.ModelId);
    }

    [Fact]
    public void AutoRouteDisabledNeverSwitchesModels()
    {
        var roles = new AiRoles
        {
            Planner = new RoleAssignment("p1", "gpt-big"),
            Lightweight = new RoleAssignment("p1", "gpt-small"),
            AutoRoute = false,
        };
        var result = Router(roles).Resolve(ModelRole.Planner, "What is 2+2?");
        Assert.Equal("gpt-big", result.Value!.ModelId);
    }

    [Fact]
    public void MissingProviderFailsCleanly()
    {
        var roles = new AiRoles { Planner = new RoleAssignment("gone", "m") };
        var result = Router(roles).Resolve(ModelRole.Planner);
        Assert.True(result.IsFailure);
        Assert.Equal("provider-missing", result.Error!.Code);
    }

    private sealed class FakeProvider : IAIProvider
    {
        private readonly ModelCapabilities _caps;
        public FakeProvider(string model, ModelCapabilities caps) => _caps = caps;
        public ProviderConfig Config => Cfg;
        public Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken ct) => throw new NotImplementedException();
        public Task<ConnectionTestResult> ValidateConnectionAsync(CancellationToken ct) => throw new NotImplementedException();
        public ModelCapabilities GetCapabilities(string modelId) => _caps;
        public Task<ChatResponse> SendChatAsync(ChatRequest request, IStreamObserver? observer, CancellationToken ct) => throw new NotImplementedException();
    }
}
