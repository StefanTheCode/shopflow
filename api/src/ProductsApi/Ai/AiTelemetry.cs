using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace ProductsApi.Ai;

public static class AiTelemetry
{
    // ActivitySource + Meter name used by UseOpenTelemetry() on the chat and embedding pipelines.
    public const string SourceName = "ShopFlow.Ai";

    // B6: traces (one span per model call, nested in the HTTP request) and metrics (gen_ai.client.token.usage,
    // gen_ai.client.operation.duration) following the OpenTelemetry GenAI semantic conventions.
    public static IHostApplicationBuilder AddShopFlowTelemetry(this IHostApplicationBuilder builder)
    {
        var otel = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("ShopFlow.ProductsApi"))
            .WithTracing(tracing => tracing.AddSource(SourceName).AddAspNetCoreInstrumentation())
            .WithMetrics(metrics => metrics.AddMeter(SourceName).AddAspNetCoreInstrumentation());

        // Aspire dashboard, Jaeger, Grafana, Azure Monitor...: set OTEL_EXPORTER_OTLP_ENDPOINT to export over OTLP.
        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            otel.UseOtlpExporter();
        }

        // No backend at hand? "Ai:Telemetry:Console": true prints spans and metrics to the console.
        if (builder.Configuration.GetValue<bool>("Ai:Telemetry:Console"))
        {
            otel.WithTracing(tracing => tracing.AddConsoleExporter())
                .WithMetrics(metrics => metrics.AddConsoleExporter());
        }

        return builder;
    }
}
