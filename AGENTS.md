# ShopFlow

Demo web shop for the "AI for Developers" course. Monorepo:

| Folder                                | What                                                    | Stack                                                 |
| ------------------------------------- | ------------------------------------------------------- | ----------------------------------------------------- |
| `api/src/ProductsApi`                 | REST API (products, categories, orders, reports)        | .NET 10, ASP.NET Core controllers, EF Core 10, Npgsql |
| `api/src/ProductsApi.Reports`         | Sales report JSON for the finance team (fixed contract) | class library                                         |
| `api/tests/ProductsApi.Tests`         | Unit + integration tests                                | xUnit v3, AwesomeAssertions, Moq                      |
| `api/tests/ProductsApi.Reports.Tests` | Contract test for the report JSON                       | xUnit v3                                              |
| `web/`                                | Shop, orders and admin pages                            | Next.js 16 (App Router), React 19, Tailwind 4         |
| `docker-compose.yml`                  | Postgres 17 + pgvector (user/password/db: `shopflow`)   | Docker                                                |

Request flow: browser → Next.js server component → `web/lib/api.ts` → ProductsApi (`http://localhost:5080`) → Postgres.

## Commands (run from the repo root unless noted)

```bash
docker compose up -d                          # Postgres on localhost:5432 (needed by the API and the integration tests)
dotnet build                                  # whole solution (ShopFlow.slnx)
dotnet test                                   # all .NET tests (integration tests create and drop their own database)
dotnet run --project api/src/ProductsApi      # API on http://localhost:5080, API reference at /scalar
cd web && npm install && npm run dev          # web on http://localhost:3000
cd web && npm run lint && npm test            # eslint + vitest
```

- The API migrates and seeds the database on startup (16 products, 4 categories, 1000 orders).
- `./lesson.ps1 u05` / `./lesson.sh u05` resets the repo and the database to a lesson state.
- Windows: stop `dotnet run` before `dotnet test`, a running API locks the DLLs.
- Parallel work: `claude -w <name>` creates a worktree in `.claude/worktrees/<name>/` (gitignored files listed in
  `.worktreeinclude` are copied). Run `cd web && npm install` there before any web command.

## Rules for every change

- Read the `AGENTS.md` in the folder you work in: `api/AGENTS.md` (C#) and `web/AGENTS.md` (Next.js).
- A change is done when `dotnet build` has no new warnings, `dotnet test` is green, and (for web changes) `npm run lint` and `npm test` pass. Show the output.
- Full-stack features: API endpoint + test first, then the typed client function in `web/lib/api.ts`, then the page.
- No new NuGet or npm packages without asking.
- Never read or edit `.env` or `appsettings.Production.json` (real secrets live there in production).
- Don't touch `api/src/ProductsApi/Legacy/` unless the task is about it.

## Code Review Rules

- Review every change against `REVIEW.md` (the checklist and the severity levels).

## Guardrails (hooks in `.claude/hooks/`)

- Existing tests and secret files can't be edited by an agent - add a NEW test file instead, and fix the code, not
  the test.
- Edited `.cs` / web files are formatted automatically; the agent can't finish while `dotnet test` or `npm test`
  is red.

## Skills

Reusable workflows live in `.claude/skills/<name>/SKILL.md` (`/new-endpoint`, `ef-core-review`, `/write-spec`).
Codex reads `.agents/skills/` - after changing a skill run `./scripts/sync-skills.ps1` (or `.sh`).
