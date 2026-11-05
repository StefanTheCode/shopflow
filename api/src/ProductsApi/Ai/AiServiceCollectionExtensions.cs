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

        return builder;
    }
}
