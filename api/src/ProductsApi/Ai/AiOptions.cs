namespace ProductsApi.Ai;

public enum AiProvider
{
    OpenAI,
    Ollama,
}

// Bound from the "Ai" section of appsettings.json. Switch providers by changing one value: "Provider".
// Secrets never go into appsettings: the OpenAI key comes from the OPENAI_API_KEY environment variable
// or from user-secrets (dotnet user-secrets set "Ai:OpenAI:ApiKey" "sk-...").
public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public AiProvider Provider { get; set; } = AiProvider.OpenAI;

    public OpenAISettings OpenAI { get; set; } = new();

    public OllamaSettings Ollama { get; set; } = new();

    public SupportSettings Support { get; set; } = new();

    public BudgetSettings Budget { get; set; } = new();

    public RateLimitSettings RateLimit { get; set; } = new();
}

public sealed class OpenAISettings
{
    public string ChatModel { get; set; } = "gpt-6-luna";

    // Used when the primary model fails (outage, 429, 5xx). Null = no fallback.
    public string? FallbackChatModel { get; set; }

    public string EmbeddingModel { get; set; } = "text-embedding-3-small";

    public string? ApiKey { get; set; }

    // Optional OpenAI-compatible endpoint (Azure AI Foundry, LM Studio, a proxy...). Null = api.openai.com.
    public Uri? Endpoint { get; set; }
}

public sealed class OllamaSettings
{
    public Uri Endpoint { get; set; } = new("http://localhost:11434");

    public string ChatModel { get; set; } = "llama3.2";

    public string EmbeddingModel { get; set; } = "nomic-embed-text";
}

public sealed class SupportSettings
{
    // Relative to the API's content root (api/src/ProductsApi).
    public string PoliciesPath { get; set; } = "../../../docs/policies";

    // How many chunks RAG puts into the prompt.
    public int TopK { get; set; } = 4;
}

public sealed class BudgetSettings
{
    // List prices of the chat model in USD per 1M tokens (gpt-6-luna, Nov 2026). Update them with the model.
    public decimal InputUsdPerMillionTokens { get; set; } = 0.10m;

    public decimal OutputUsdPerMillionTokens { get; set; } = 0.50m;

    // Hard stop for ONE HTTP request, across all model calls it makes (an agent makes several).
    public decimal MaxUsdPerRequest { get; set; } = 0.02m;

    // Output tokens assumed for the estimate when a call doesn't set MaxOutputTokens.
    public int AssumedOutputTokens { get; set; } = 1_000;

    public decimal Cost(long inputTokens, long outputTokens) =>
        (inputTokens * InputUsdPerMillionTokens + outputTokens * OutputUsdPerMillionTokens) / 1_000_000m;
}

public sealed class RateLimitSettings
{
    // Requests per client per window for every endpoint that calls a model.
    public int PermitLimit { get; set; } = 20;

    public int WindowSeconds { get; set; } = 60;
}
