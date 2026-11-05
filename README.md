# ShopFlow

A small online store - products, categories, promotions, orders and an admin page - used as the running project
of the "AI for Developers" course.

| Folder                        | What                                                                |
| ----------------------------- | ------------------------------------------------------------------- |
| `api/src/ProductsApi`         | REST API: .NET 10, ASP.NET Core controllers, EF Core 10, PostgreSQL |
| `api/src/ProductsApi.Reports` | Monthly sales report JSON for the finance team                      |
| `api/tests/`                  | xUnit v3 tests (unit + integration against a real Postgres)         |
| `web/`                        | Next.js 16 (App Router), React 19, Tailwind 4                       |
| `docker-compose.yml`          | PostgreSQL 17 with pgvector                                         |
| `docs/`                       | Architecture map, specs, architecture decision records (ADRs)       |

## Prerequisites

- [Git](https://git-scm.com/)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or any Docker engine with Compose v2)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) - `global.json` pins 10.0.100 or a later 10.0.x
- [Node.js 22+](https://nodejs.org/) (comes with npm)
- Optional, only to add database migrations: `dotnet tool install --global dotnet-ef`

## Run it

Run every command from the repository root unless it says `cd web`.

**1. Start the database**

```bash
docker compose up -d
```

PostgreSQL listens on `localhost:5432` (user, password and database: `shopflow`).

**2. Start the API**

```bash
dotnet run --project api/src/ProductsApi
```

- API: http://localhost:5080 (try http://localhost:5080/api/products)
- API reference (Scalar, Development only): http://localhost:5080/scalar
- On startup the API applies the EF Core migrations and seeds 4 categories, 16 products and 1000 orders.

**3. Start the web app** (second terminal)

```bash
cd web
npm install
npm run dev
```

Open http://localhost:3000. The web app calls the API at `http://localhost:5080`; set `API_URL` to point it
somewhere else.

## Test it

```bash
dotnet test                                                # all .NET tests - needs the database from step 1
dotnet test --coverage --coverage-output-format cobertura  # same, plus coverage reports in TestResults/
```

```bash
cd web
npm run lint      # eslint
npm test          # vitest
npm run build     # production build (type checks every page)
```

- The integration tests start the real API in memory and create a throwaway database (`shopflow_test_<guid>`)
  that is dropped afterwards. Point them at another server with `SHOPFLOW_TEST_DB`, an admin connection string
  without a database name.
- Windows: stop `dotnet run` before `dotnet test` - a running API locks the DLLs.

## Database

```bash
docker compose exec postgres psql -U shopflow                                             # SQL shell
dotnet ef migrations add <Name> --project api/src/ProductsApi --output-dir Data/Migrations  # new migration
docker compose down -v                                                                    # delete all data
```

After `docker compose down -v`, the next `docker compose up -d` + API start creates and seeds a fresh database.

## Course lessons

Every lesson has a start and an end branch (`u07-start`, `u07-end`, ...). Jump between them with:

```powershell
./lesson.ps1 u07        # start of U07
./lesson.ps1 u07 end    # finished U07
```

```bash
./lesson.sh u07 end
```

The scripts discard local changes and reset the `shopflow` database (it is re-seeded on the next API start).

## Docs

- [`docs/architecture.md`](docs/architecture.md) - how the pieces talk, request flow, riskiest areas
- [`docs/specs/`](docs/specs/) - feature specs with acceptance criteria
- [`docs/adr/`](docs/adr/) - architecture decision records
- [`AGENTS.md`](AGENTS.md), [`api/AGENTS.md`](api/AGENTS.md), [`web/AGENTS.md`](web/AGENTS.md) - conventions for
  humans and AI agents
- [`REVIEW.md`](REVIEW.md) - code review checklist
