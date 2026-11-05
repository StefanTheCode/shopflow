using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProductsApi.Ai;
using ProductsApi.Tests.Fakes;

namespace ProductsApi.Tests.Ai;

// The IChatClient the app gets is a pipeline: cache -> cost guard -> OpenTelemetry -> provider (+ fallback).
public class AiPipelineTests
{
    [Fact]
    public void Pipeline_WrapsTheProviderInCacheCostGuardAndTelemetry()
    {
        var provider = new FakeChatClient();
        var chat = Build(provider: provider).GetRequiredService<IChatClient>();

        chat.GetService<DistributedCachingChatClient>().Should().NotBeNull();
        chat.GetService<CostGuardChatClient>().Should().NotBeNull();
        chat.GetService<OpenTelemetryChatClient>().Should().NotBeNull();
        chat.GetService<FakeChatClient>().Should().BeSameAs(provider);
    }

    [Fact]
    public async Task IdenticalRequests_AreAnsweredFromTheCache()
    {
        var provider = new FakeChatClient().Reply("Waterproof and grippy.");
        var chat = Build(provider: provider).GetRequiredService<IChatClient>();

        var first = await chat.GetResponseAsync("Describe the trail shoes", cancellationToken: TestContext.Current.CancellationToken);
        var second = await chat.GetResponseAsync("Describe the trail shoes", cancellationToken: TestContext.Current.CancellationToken);

        second.Text.Should().Be(first.Text);
        provider.Requests.Should().HaveCount(1, "the second answer cost nothing");
    }

#pragma warning disable MEAI001 // OrderedFailoverChatClient is experimental in Microsoft.Extensions.AI 10.11
    [Theory]
    [InlineData("gpt-6.1-terra", true)]
    [InlineData("", false)]
    public void FallbackModel_TurnsTheProviderIntoAnOrderedFailoverClient(string fallbackModel, bool expectFailover)
    {
        var services = Build(new() { ["Ai:OpenAI:ApiKey"] = "sk-test", ["Ai:OpenAI:FallbackChatModel"] = fallbackModel });

        var provider = services.GetRequiredKeyedService<IChatClient>(AiServiceCollectionExtensions.ProviderKey);

        (provider.GetService<OrderedFailoverChatClient>() is not null).Should().Be(expectFailover);
    }

    [Fact]
    public async Task Failover_AnswersWithTheFallbackWhenThePrimaryFails()
    {
        var broken = new FakeChatClient(); // nothing queued -> throws, like a 503 from the provider
        var fallback = new FakeChatClient().Reply("Answer from the fallback model");
        using var chat = new OrderedFailoverChatClient([broken, fallback], leaveOpen: true);

        var response = await chat.GetResponseAsync("Hi", cancellationToken: TestContext.Current.CancellationToken);

        response.Text.Should().Be("Answer from the fallback model");
    }
#pragma warning restore MEAI001

    private static IServiceProvider Build(Dictionary<string, string?>? settings = null, IChatClient? provider = null)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Testing", DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(settings ?? []);
        builder.AddShopFlowAi();
        if (provider is not null)
        {
            builder.Services.AddKeyedSingleton(AiServiceCollectionExtensions.ProviderKey, provider);
        }

        return builder.Build().Services;
    }
}
