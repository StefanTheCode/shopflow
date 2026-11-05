# ShopFlow architecture

A map of the codebase for new developers (and agents). Generated with an AI agent from a read-only pass over the
repo, then checked by hand.

## The big picture

```mermaid
flowchart LR
    Browser -->|HTML, server-rendered| Web["web/ - Next.js 16<br/>server components"]
    Web -->|"lib/api.ts (fetch, no-store)"| Api["api/src/ProductsApi<br/>ASP.NET Core, :5080"]
    Api -->|EF Core 10 + Npgsql| Db[("Postgres 17<br/>docker compose, :5432")]
    Api --> Reports["ProductsApi.Reports<br/>finance JSON contract"]
```

- **web/** (Next.js 16, App Router, `cacheComponents` on): every page is a server component. Pages never call
  `fetch` directly; they use the typed functions in `web/lib/api.ts`, which read `API_URL`
  (default `http://localhost:5080`). The browser only talks to Next.js.
- **api/src/ProductsApi** (.NET 10): controllers → services → repositories → `AppDbContext`. Pure business rules
  live in `Domain/` (for example `Promotion`). On startup the API applies EF Core migrations and seeds 4 categories,
  16 products and 1000 orders (`Data/SeedData.cs`, deterministic with `Random(42)`).
- **api/src/ProductsApi.Reports**: builds the monthly sales report JSON that finance imports into Excel. The format
  is a contract, guarded by `SalesReportContractTests`.
- **Postgres**: one database `shopflow` (`docker-compose.yml`, image `pgvector/pgvector:pg17`). Integration tests
  create and drop their own `shopflow_test_<guid>` database.

## Endpoints

| Area       | Endpoints                                                                                                                                                               | Notes                                            |
| ---------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------ |
| Products   | `GET /api/products?page&pageSize&categoryId`, `GET /api/products/{id}`, `GET /api/products/new?days=30`, `GET /api/products/count`, `POST`, `PUT /{id}`, `DELETE /{id}` | list + details include `discountedPrice`         |
| Categories | `GET /api/categories`                                                                                                                                                   | controller uses the repository directly (legacy) |
| Promotions | `GET /api/promotions`, `GET /api/promotions/{id}`, `POST /api/promotions`                                                                                               | see `docs/specs/category-promotions.md`          |
| Orders     | `GET /api/orders`, `GET /api/orders/{id}`, `POST /api/orders`                                                                                                           | prices come from `Legacy/PricingEngine`          |
| Reports    | `GET /api/reports/sales?year&month`                                                                                                                                     | controller uses `AppDbContext` directly          |

Errors: an `ArgumentException` from a service becomes a 400 ProblemDetails (`BadRequestExceptionHandler`), model
validation failures are 400 too, anything else is a 500.

## Request flow: creating an order

The web app has no checkout yet; orders are created through the API (Scalar at `/scalar`, or curl).

```mermaid
sequenceDiagram
    autonumber
    participant C as Client (Scalar / curl)
    participant OC as OrdersController
    participant OS as OrderService
    participant PR as ProductRepository
    participant PE as Legacy.PricingEngine
    participant OR as OrderRepository
    participant DB as Postgres

    C->>OC: POST /api/orders {customerEmail, tier, couponCode, lines[]}
    OC->>OC: model validation (email, at least one line, quantity 1-1000)
    OC->>OS: CreateAsync(request, ct)
    OS->>PR: GetByIdsAsync(productIds)
    PR->>DB: SELECT products + categories WHERE id IN (...)
    DB-->>PR: products
    OS-->>OC: ArgumentException if a product id is unknown (→ 400)
    loop every line
        OS->>PE: Calculate(product, quantity, tier, coupon)
        PE-->>OS: unit price
    end
    OS->>OS: subtotal, shipping (by heaviest item, free from $100), total
    OS->>OR: AddAsync(order) + SaveChangesAsync
    OR->>DB: INSERT order + lines
    OS-->>OC: OrderDto
    OC-->>C: 201 Created + Location /api/orders/{id}
```

## The 5 riskiest areas

| #   | Area                                        | Why it is risky                                                                                                                                                                                                                                     | Status                                                                 |
| --- | ------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------- |
| 1   | `Legacy/PricingEngine.cs`                   | ~190 lines of rules nobody fully remembers, no tests, defaults to `DateTime.Now` (server local time), banker's rounding, special cases for coupons and categories. Every order price goes through it.                                               | Open - lock it with characterization tests before changing anything    |
| 2   | Order creation (`OrderService.CreateAsync`) | Pricing, shipping and totals in one method. An order without lines crashed in `CalculateShipping` with a 500 (`logs/sample-error.log`). Checkout does **not** apply category promotions, so the shop can show a lower price than the order charges. | Empty order: fixed (400 at the API edge). Promotions at checkout: open |
| 3   | `GET /api/orders`                           | Ran 1 + 1000 queries (one per order) and returns every order unpaged (~400 KB).                                                                                                                                                                     | N+1: fixed (1 query). Paging: open                                     |
| 4   | No authentication                           | Every write endpoint (products, promotions, orders) is public.                                                                                                                                                                                      | Open                                                                   |
| 5   | Reports contract                            | Finance parses the JSON in Excel; any change in casing, enum format, dates or nulls breaks them. The project still targets net8.0 + Newtonsoft.Json.                                                                                                | Open - upgrade only with the contract test green                       |

Also worth knowing: `.env` and `appsettings.Production.json` hold **fake** secrets for the course; real ones never
go into the repo.
