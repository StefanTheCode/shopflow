using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ProductsApi.Ai;
using ProductsApi.Tests.Fakes;

namespace ProductsApi.Tests.Ai;

public class CostGuardChatClientTests
{
    // Easy numbers: $1 per 1M input tokens, $10 per 1M output tokens, 100 output tokens assumed -> ~$0.001 per call.
    private static readonly BudgetSettings Prices = new()
    {
        InputUsdPerMillionTokens = 1m,
        OutputUsdPerMillionTokens = 10m,
        AssumedOutputTokens = 100,
    };

    private readonly FakeChatClient _model = new();
    private readonly HttpContextAccessor _http = new() { HttpContext = new DefaultHttpContext() };

    [Fact]
    public async Task UnderBudget_CallsTheModel()
    {
        _model.Reply("ok");

        var response = await Guard(maxUsd: 0.01m).GetResponseAsync("Hi", cancellationToken: TestContext.Current.CancellationToken);

        response.Text.Should().Be("ok");
    }

    [Fact]
    public async Task EstimateOverBudget_ThrowsBeforeTheModelIsCalled()
    {
        var act = () => Guard(maxUsd: 0.0005m).GetResponseAsync("Hi", cancellationToken: TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<AiBudgetExceededException>()).WithMessage("*limit is $0.0005*");
        _model.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Spending_AddsUpAcrossModelCallsInTheSameHttpRequest()
    {
        var guard = Guard(maxUsd: 0.01m);
        _model.Reply(Expensive()); // 1000 in + 900 out = $0.010

        await guard.GetResponseAsync("first call", cancellationToken: TestContext.Current.CancellationToken);
        var second = () => guard.GetResponseAsync("second call", cancellationToken: TestContext.Current.CancellationToken);

        await second.Should().ThrowAsync<AiBudgetExceededException>();
    }

    [Fact]
    public async Task WithoutAnHttpRequest_EveryCallGetsItsOwnBudget()
    {
        _http.HttpContext = null;
        var guard = Guard(maxUsd: 0.011m);
        _model.Reply(Expensive()).Reply("ok");

        await guard.GetResponseAsync("first call", cancellationToken: TestContext.Current.CancellationToken);
        var second = await guard.GetResponseAsync("second call", cancellationToken: TestContext.Current.CancellationToken);

        second.Text.Should().Be("ok");
    }

    private static ChatResponse Expensive() =>
        new(new ChatMessage(ChatRole.Assistant, "long answer")) { Usage = new UsageDetails { InputTokenCount = 1_000, OutputTokenCount = 900 } };

    private CostGuardChatClient Guard(decimal maxUsd)
    {
        var options = new AiOptions
        {
            Budget = new BudgetSettings
            {
                InputUsdPerMillionTokens = Prices.InputUsdPerMillionTokens,
                OutputUsdPerMillionTokens = Prices.OutputUsdPerMillionTokens,
                AssumedOutputTokens = Prices.AssumedOutputTokens,
                MaxUsdPerRequest = maxUsd,
            },
        };
        return new CostGuardChatClient(_model, Options.Create(options), _http, NullLogger<CostGuardChatClient>.Instance);
    }
}
