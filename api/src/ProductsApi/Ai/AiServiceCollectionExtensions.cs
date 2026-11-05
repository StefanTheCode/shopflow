using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OllamaSharp;
using OpenAI;
using ProductsApi.Ai.Agents;
using ProductsApi.Ai.Support;

namespace ProductsApi.Ai;

public static class AiServiceCollectionExtensions
{
    // The raw provider client (OpenAI or Ollama). The app never uses it directly - it gets the pipeline below.
    public const string ProviderKey = "ai-provider";

    // Everything AI-related is registered here, so Program.cs stays one line: builder.AddShopFlowAi().
    public static IHostApplicationBuilder AddShopFlowAi(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<AiOptions>()
            .BindConfiguration(AiOptions.SectionName)
            .Configure<IConfiguration>((ai, config) =>
            {
                if (string.IsNullOrWhiteSpace(ai.OpenAI.ApiKey))
                {
                    ai.OpenAI.ApiKey = config["OPENAI_API_KEY"];
                }
            });

        builder.Services.AddDistributedMemoryCache(); // dev: in memory. Production: AddStackExchangeRedisCache
        builder.Services.AddHttpContextAccessor();

        builder.Services.AddKeyedSingleton<IChatClient>(ProviderKey, (services, _) => CreateChatClient(Options(services)));

        // The production pipeline. The first Use is the outermost layer:
        // cache hit -> no budget check, no tokens, no provider call, no span.
        var logPrompts = builder.Environment.IsDevelopment(); // prompts + answers in traces: dev only
        builder.Services.AddChatClient(services => services.GetRequiredKeyedService<IChatClient>(ProviderKey))
            .UseDistributedCache()
            .Use((inner, services) => ActivatorUtilities.CreateInstance<CostGuardChatClient>(services, inner))
            .UseOpenTelemetry(sourceName: AiTelemetry.SourceName, configure: otel => otel.EnableSensitiveData = logPrompts);

        builder.Services.AddEmbeddingGenerator(services => CreateEmbeddingGenerator(Options(services)))
            .UseDistributedCache()
            .UseOpenTelemetry(sourceName: AiTelemetry.SourceName);

        builder.Services.AddScoped<ProductCopywriter>();
        builder.Services.AddScoped<ProductEmbeddings>();
        builder.Services.AddScoped<ProductSearch>();
        builder.Services.AddScoped<PolicyStore>();
        builder.Services.AddScoped<SupportAssistant>();

        builder.Services.AddSingleton<SupportConversationStore>();
        builder.Services.AddScoped<SupportTools>();
        builder.Services.AddScoped<SupportAgent>();

        builder.Services.AddAiRateLimiting();
        builder.Services.AddExceptionHandler<AiExceptionHandler>();

        return builder;
    }

    private static AiOptions Options(IServiceProvider services) => services.GetRequiredService<IOptions<AiOptions>>().Value;

    private static IChatClient CreateChatClient(AiOptions ai) => ai.Provider switch
    {
        AiProvider.OpenAI => CreateOpenAIChatClient(ai.OpenAI),
        AiProvider.Ollama => new OllamaApiClient(ai.Ollama.Endpoint, ai.Ollama.ChatModel),
        _ => throw new AiNotConfiguredException($"Unknown AI provider '{ai.Provider}'."),
    };

    private static IEmbeddingGenerator<string, Embedding<float>> CreateEmbeddingGenerator(AiOptions ai) => ai.Provider switch
    {
        AiProvider.OpenAI => CreateOpenAIClient(ai.OpenAI).GetEmbeddingClient(ai.OpenAI.EmbeddingModel).AsIEmbeddingGenerator(),
        AiProvider.Ollama => new OllamaApiClient(ai.Ollama.Endpoint, ai.Ollama.EmbeddingModel),
        _ => throw new AiNotConfiguredException($"Unknown AI provider '{ai.Provider}'."),
    };

    private static IChatClient CreateOpenAIChatClient(OpenAISettings settings)
    {
        var openAI = CreateOpenAIClient(settings);
        var primary = openAI.GetChatClient(settings.ChatModel).AsIChatClient();
        if (string.IsNullOrWhiteSpace(settings.FallbackChatModel))
        {
            return primary;
        }

        var fallback = openAI.GetChatClient(settings.FallbackChatModel).AsIChatClient();

        // The primary fails before it answers (outage, 429, 5xx) -> the same request goes to the fallback model.
#pragma warning disable MEAI001 // OrderedFailoverChatClient is marked experimental in Microsoft.Extensions.AI 10.11
        return new OrderedFailoverChatClient([primary, fallback], leaveOpen: false);
#pragma warning restore MEAI001
    }

    private static OpenAIClient CreateOpenAIClient(OpenAISettings openAI)
    {
        if (string.IsNullOrWhiteSpace(openAI.ApiKey))
        {
            throw new AiNotConfiguredException(
                "No OpenAI API key. Set the OPENAI_API_KEY environment variable " +
                "or run: dotnet user-secrets set \"Ai:OpenAI:ApiKey\" \"sk-...\" --project api/src/ProductsApi");
        }

        var options = new OpenAIClientOptions();
        if (openAI.Endpoint is not null)
        {
            options.Endpoint = openAI.Endpoint;
        }

        return new OpenAIClient(new ApiKeyCredential(openAI.ApiKey), options);
    }
}
