using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace ProductsApi.Ai;

// B6: middleware in the IChatClient pipeline. Before each model call: is there budget left for this HTTP request?
// After it: log the real token usage and what it cost.
public sealed class CostGuardChatClient(
    IChatClient inner,
    IOptions<AiOptions> options,
    IHttpContextAccessor http,
    ILogger<CostGuardChatClient> logger) : DelegatingChatClient(inner)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? chatOptions = null, CancellationToken cancellationToken = default)
    {
        var (budget, spending, list) = (options.Value.Budget, CurrentSpending(), messages.ToList());
        EnsureBudget(list, chatOptions, budget, spending);

        var response = await base.GetResponseAsync(list, chatOptions, cancellationToken);

        Record(response.Usage, response.ModelId ?? chatOptions?.ModelId, budget, spending);
        return response;
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? chatOptions = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var (budget, spending, list) = (options.Value.Budget, CurrentSpending(), messages.ToList());
        EnsureBudget(list, chatOptions, budget, spending);

        UsageDetails? usage = null;
        string? model = null;
        await foreach (var update in base.GetStreamingResponseAsync(list, chatOptions, cancellationToken))
        {
            foreach (var content in update.Contents.OfType<UsageContent>())
            {
                (usage ??= new UsageDetails()).Add(content.Details);
            }

            model ??= update.ModelId;
            yield return update;
        }

        Record(usage, model ?? chatOptions?.ModelId, budget, spending);
    }

    private static void EnsureBudget(List<ChatMessage> messages, ChatOptions? chatOptions, BudgetSettings budget, Spending spending)
    {
        // ~4 characters per token in English: good enough for a guard rail (exact counts: Microsoft.ML.Tokenizers).
        var inputTokens = messages.Sum(m => m.Text.Length) / 4;
        var outputTokens = chatOptions?.MaxOutputTokens ?? budget.AssumedOutputTokens;
        var estimate = spending.Usd + budget.Cost(inputTokens, outputTokens);

        if (estimate > budget.MaxUsdPerRequest)
        {
            throw new AiBudgetExceededException(string.Create(CultureInfo.InvariantCulture,
                $"This request would cost about ${estimate:0.0000}; the limit is ${budget.MaxUsdPerRequest:0.0000} per request."));
        }
    }

    private void Record(UsageDetails? usage, string? model, BudgetSettings budget, Spending spending)
    {
        if (usage is null)
        {
            logger.LogWarning("AI call to {Model} reported no token usage", model);
            return;
        }

        var cost = budget.Cost(usage.InputTokenCount ?? 0, usage.OutputTokenCount ?? 0);
        spending.Usd += cost;

        logger.LogInformation(
            "AI call to {Model}: {InputTokens} input + {OutputTokens} output tokens = ${Cost:0.000000} (this request so far: ${RequestCost:0.000000})",
            model, usage.InputTokenCount, usage.OutputTokenCount, cost, spending.Usd);
    }

    // Spending is tracked per HTTP request. Outside a request (a background job) every call gets its own budget.
    private Spending CurrentSpending()
    {
        var items = http.HttpContext?.Items;
        if (items is null)
        {
            return new Spending();
        }

        if (items[typeof(Spending)] is not Spending spending)
        {
            items[typeof(Spending)] = spending = new Spending();
        }

        return spending;
    }

    private sealed class Spending
    {
        public decimal Usd { get; set; }
    }
}
