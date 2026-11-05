# ProductsApi - C# conventions

.NET 10, C# 14, nullable enabled, file-scoped namespaces, braces always (see `.editorconfig`).

## Architecture

- Controller → Service → Repository → EF Core (`AppDbContext`). One class per layer, interface next to it (`IProductService` + `ProductService`).
- Controllers are thin: bind the request, call one service method, map the result to `Ok` / `NotFound` / `CreatedAtAction`. No `AppDbContext` in controllers.
  Known exceptions you should NOT copy: `CategoriesController` (uses a repository directly) and `ReportsController` (uses the DbContext).
- Business rules live in services (or in `Domain/` when they are pure). Repositories only query and save.
- Request/response types are records in `Contracts/`. Validate input with DataAnnotations on the request records.
- A service throws `ArgumentException` (or `ArgumentOutOfRangeException`) for invalid input; `BadRequestExceptionHandler` turns it into a 400 ProblemDetails. Don't catch it in controllers.
- Register new services and repositories in `Program.cs` as scoped.

## C# style

- Primary constructors for dependency injection: `public class OrderService(IOrderRepository orders, TimeProvider time) : IOrderService`.
- Every async method takes a `CancellationToken ct` as the last parameter and passes it to every async call it makes.
- Time: inject `TimeProvider` and call `time.GetUtcNow()`. Never use `DateTime.Now` or `DateTime.UtcNow` - they make code untestable. Store UTC only, name the property `...Utc`.
- Money is `decimal`. Configure precision in `AppDbContext` (`HasPrecision(18, 2)`).

## EF Core

- Reads: `AsNoTracking()` and project with `Select` straight into a DTO. Never load a collection and then query per item (N+1).
- New entity or column → add a migration in the same change:
  `dotnet ef migrations add <Name> --project api/src/ProductsApi --output-dir Data/Migrations`

## Tests (`api/tests/ProductsApi.Tests`)

- xUnit v3 + AwesomeAssertions (`result.Should().Be(...)`; this is not FluentAssertions) + Moq.
- Name tests `Method_Scenario_ExpectedResult`.
- Unit tests for services with mocked repositories; use `FakeTimeProvider` for anything time-based.
- Integration tests use `ProductsApiFactory` (real API + throwaway Postgres database) and `TestContext.Current.CancellationToken`.
- Every new endpoint gets at least one integration test.
