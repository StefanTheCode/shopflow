---
name: new-endpoint
description: Scaffold a full-stack ShopFlow endpoint - controller, service, repository, integration test and a typed client function in web/lib/api.ts.
argument-hint: "<METHOD> <route>, e.g. GET /api/categories/{id}/products"
disable-model-invocation: true
---

# New endpoint: $ARGUMENTS

Add the endpoint `$ARGUMENTS` to ShopFlow, end to end, following `api/AGENTS.md` and `web/AGENTS.md`.
If the method, the route or what it returns is unclear, ask before writing code.

## Steps

1. **Find the closest existing endpoint** in `api/src/ProductsApi/Controllers/` and copy its style.
2. **Contract** - reuse an existing DTO from `Contracts/` when it fits. New request/response types are records in
   `Contracts/<Area>Contracts.cs`, request fields validated with DataAnnotations.
3. **Repository** - the query goes in `Repositories/<Area>Repository.cs` (interface + class in the same file).
   Reads: `AsNoTracking()` + `Select` into the DTO. Pass `CancellationToken ct` to every async EF call.
4. **Service** - business rules in `Services/<Area>Service.cs`. Invalid input → `ArgumentException` (400).
   Not found → return `null`. Time → `TimeProvider`, never `DateTime.Now`/`UtcNow`.
5. **Controller** - thin: route attribute with constraints (`{id:int}`), `CancellationToken ct` as the last
   parameter, `NotFound()` for `null`, `Ok(...)` or `CreatedAtAction(...)` otherwise.
6. **Program.cs** - register new services/repositories as scoped.
7. **Integration test** in a NEW file `api/tests/ProductsApi.Tests/<Feature>EndpointsTests.cs` with
   `ProductsApiFactory` (existing test files are protected by a hook - add a new class, don't edit old ones):
   the happy path with exact values from the seed data, plus 404 / 400 cases. Use
   `TestContext.Current.CancellationToken`.
8. **Web client** - a typed function in `web/lib/api.ts` next to the others (reuse `get<T>()` and the existing
   types). Don't change pages unless asked.
9. **Verify** and show the summary lines:
   - `dotnet build` (no new warnings) and `dotnet test`
   - `cd web && npm run lint && npx tsc --noEmit`

## Done when

- `curl` / Scalar shows the endpoint returning the right data and status codes.
- The new integration test fails without the change and passes with it.
- The client function compiles and matches the JSON the API returns (camelCase).
