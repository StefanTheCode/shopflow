# ShopFlow

Online store: products, orders and an admin page.

- `api/` - backend (ASP.NET Core)
- `web/` - frontend (Next.js)

## Run

Requires the .NET 8 SDK and Node.

```
cd api/src/ProductsApi
dotnet run
```

The API listens on http://localhost:5000. Swagger is at /swagger.

```
cd web
npm start
```

## MCP server (Build AI track)

`api/src/ShopFlow.Mcp` exposes products and orders to AI agents over MCP at http://localhost:5200/mcp.
See [api/src/ShopFlow.Mcp/README.md](api/src/ShopFlow.Mcp/README.md) for the tools and how to connect
Claude Code, GitHub Copilot and Codex.
