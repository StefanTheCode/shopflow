using ShopFlow.Mcp;

var builder = WebApplication.CreateBuilder(args);

// The MCP server is a client of the ProductsApi: it never touches the database itself.
builder.Services.AddHttpClient<ShopFlowApiClient>(http =>
    http.BaseAddress = new Uri(builder.Configuration["ShopFlowApi:BaseUrl"] ?? "http://localhost:5080/"));

builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true) // the default since MCP 2026-07-28 - explicit for readers
    .WithToolsFromAssembly();

var app = builder.Build();

app.MapMcp("/mcp");

app.Run();

public partial class Program;
