# ShopFlow MCP server

An MCP server (Model Context Protocol, C# SDK `ModelContextProtocol.AspNetCore` 2.3.1) that lets any AI agent -
Claude Code, GitHub Copilot, Codex - look up ShopFlow products and orders.

```
AI agent ──MCP (stateless HTTP)──▶ ShopFlow.Mcp :5200/mcp ──HTTP──▶ ProductsApi :5080 ──▶ Postgres
```

The MCP server is a thin adapter over the ProductsApi. It never opens the database: validation, business rules,
rate limits and the OpenAI key stay in one place - the API.

## Tools (all read-only)

| Tool | What it does | API call |
|---|---|---|
| `search_products` | Semantic search ("something for running in the rain"); keyword fallback when the API has no AI key | `GET /api/products/semantic-search` |
| `get_product` | One product by id | `GET /api/products/{id}` |
| `list_low_stock` | Products with stock <= threshold (default 5) | `GET /api/products/low-stock` |
| `get_order_summary` | Order date, items, totals - without the customer's e-mail | `GET /api/orders/{id}` |

## Run

```bash
docker compose up -d                                  # Postgres
dotnet run --project api/src/ProductsApi              # API on http://localhost:5080
dotnet run --project api/src/ShopFlow.Mcp             # MCP on http://localhost:5200/mcp
```

Point it at another API with `ShopFlowApi__BaseUrl=http://localhost:5280/` (note the trailing slash).

Smoke test - one JSON-RPC POST, no session and no `initialize` needed (stateless HTTP):

```bash
curl -s -X POST http://localhost:5200/mcp \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/list"}'
```

The answer is a server-sent event (`event: message` / `data: {...}`). Without `text/event-stream` in `Accept`
the server answers `406 Not Acceptable`.

## Connect an agent

Claude Code:

```bash
claude mcp add --transport http shopflow http://localhost:5200/mcp
```

GitHub Copilot in VS Code - `.vscode/mcp.json` (the key is `servers`):

```json
{
  "servers": {
    "shopflow": {
      "type": "http",
      "url": "http://localhost:5200/mcp"
    }
  }
}
```

Copilot CLI: `copilot mcp add --transport http shopflow http://localhost:5200/mcp`

Codex - `~/.codex/config.toml` (or `.codex/config.toml` in the repo):

```toml
[mcp_servers.shopflow]
url = "http://localhost:5200/mcp"
```

or `codex mcp add shopflow --url http://localhost:5200/mcp`.

Then ask: "Which ShopFlow products are low on stock, and is there anything for hiking in the rain?"
