using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pgvector.EntityFrameworkCore;
using ProductsApi.Data;
using ProductsApi.Tests.Fakes;

namespace ProductsApi.Tests;

// Runs the real API against a fresh, throwaway Postgres database (migrated + seeded on startup).
// Needs Postgres running: `docker compose up -d` from the repo root.
// Override the server with SHOPFLOW_TEST_DB (an admin connection string without a database name).
// AI providers are replaced by fakes - tests never need an API key.
public class ProductsApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static readonly string AdminConnection =
        Environment.GetEnvironmentVariable("SHOPFLOW_TEST_DB")
        ?? "Host=localhost;Port=5432;Username=shopflow;Password=shopflow;Database=postgres";

    private readonly string _database = $"shopflow_test_{Guid.NewGuid():N}";

    public FakeChatClient ChatClient { get; } = new();

    public FakeEmbeddingGenerator EmbeddingGenerator { get; } = new();

    public bool UseFakeAi { get; init; } = true;

    private string TestConnection => new NpgsqlConnectionStringBuilder(AdminConnection) { Database = _database }.ConnectionString;

    public async ValueTask InitializeAsync()
    {
        await using var connection = new NpgsqlConnection(AdminConnection);
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{_database}\"", connection);
        await create.ExecuteNonQueryAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Ai:RateLimit:PermitLimit", "10000"); // RateLimitingTests turn it down on purpose
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(TestConnection, npgsql => npgsql.UseVector()));

            if (UseFakeAi)
            {
                services.RemoveAll<IChatClient>();
                services.AddSingleton<IChatClient>(ChatClient);
                services.RemoveAll<IEmbeddingGenerator<string, Embedding<float>>>();
                services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(EmbeddingGenerator);
            }
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(AdminConnection);
        await connection.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_database}\" WITH (FORCE)", connection);
        await drop.ExecuteNonQueryAsync();
    }
}

internal static class ServiceCollectionExtensions
{
    public static void RemoveAll<T>(this IServiceCollection services)
    {
        foreach (var descriptor in services.Where(d => d.ServiceType == typeof(T)).ToList())
        {
            services.Remove(descriptor);
        }
    }
}
