using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OllamaSharp;
using ProductsApi.Ai.Agents;
using ProductsApi.Ai.Support;
using OpenAI;

namespace ProductsApi.Ai;

public static class AiServiceCollectionExtensions
{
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

        // The rest of the app only ever sees IChatClient. The provider is a config value.
        builder.Services.AddChatClient(services =>
        {
            var ai = services.GetRequiredService<IOptions<AiOptions>>().Value;
            return ai.Provider switch
            {
                AiProvider.OpenAI => CreateOpenAIClient(ai.OpenAI).GetChatClient(ai.OpenAI.ChatModel).AsIChatClient(),
                AiProvider.Ollama => new OllamaApiClient(ai.Ollama.Endpoint, ai.Ollama.ChatModel),
                _ => throw new AiNotConfiguredException($"Unknown AI provider '{ai.Provider}'."),
            };
        });

        builder.Services.AddEmbeddingGenerator(services =>
        {
            var ai = services.GetRequiredService<IOptions<AiOptions>>().Value;
            return ai.Provider switch
            {
                AiProvider.OpenAI => CreateOpenAIClient(ai.OpenAI).GetEmbeddingClient(ai.OpenAI.EmbeddingModel).AsIEmbeddingGenerator(),
                AiProvider.Ollama => new OllamaApiClient(ai.Ollama.Endpoint, ai.Ollama.EmbeddingModel),
                _ => throw new AiNotConfiguredException($"Unknown AI provider '{ai.Provider}'."),
            };
        });

        builder.Services.AddScoped<ProductCopywriter>();
        builder.Services.AddScoped<ProductEmbeddings>();
        builder.Services.AddScoped<ProductSearch>();
        builder.Services.AddScoped<PolicyStore>();
        builder.Services.AddScoped<SupportAssistant>();

        builder.Services.AddDistributedMemoryCache(); // dev: in memory. Production: AddStackExchangeRedisCache
        builder.Services.AddSingleton<SupportConversationStore>();
        builder.Services.AddScoped<SupportTools>();
        builder.Services.AddScoped<SupportAgent>();
        builder.Services.AddExceptionHandler<AiExceptionHandler>();

        return builder;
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
