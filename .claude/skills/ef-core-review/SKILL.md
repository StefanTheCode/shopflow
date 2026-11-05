---
name: ef-core-review
description: Review or write Entity Framework Core queries against ShopFlow's performance checklist (N+1, AsNoTracking, projections, pagination, CancellationToken). Use when writing, changing or reviewing EF Core / LINQ queries, repositories, DbContext code or migrations, or when an API endpoint is slow.
---

# EF Core review

Check every EF Core query you write or review against this list. Report each problem as
`file:line - problem - fix`, most expensive first. If everything passes, say so in one line.

## Checklist

1. **N+1** - no query inside a loop (`foreach` + `await repo.GetXAsync(id)`), no lazy-loaded navigation in a loop.
   Load related data in the same query with a projection (or `Include`).
2. **Read-only queries** use `AsNoTracking()`.
3. **Projection** - `Select` straight into the DTO, only the columns the caller needs. Don't load whole entities
   (with `Description` and everything else) just to map three fields.
4. **Filtering happens in SQL** - `Where` before `ToListAsync()`, never `ToListAsync()` and then filter in memory.
   Watch for methods EF can't translate (custom C# methods inside the expression).
5. **Bounded results** - lists are paged (`Skip`/`Take` with a max page size) or naturally small. A stable
   `OrderBy` before `Skip`/`Take`.
6. **CancellationToken** - every `ToListAsync`, `FirstOrDefaultAsync`, `AnyAsync`, `SaveChangesAsync` gets `ct`.
7. **Counting** - `CountAsync`/`AnyAsync` instead of loading rows to count them.
8. **Migrations** - a model change has a migration in the same change, and the generated SQL does what you expect.

## Measure, don't guess

Turn on SQL logging for one run and count the commands for a single request:

```bash
# PowerShell: ${env:Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command} = "Information"
dotnet run --project api/src/ProductsApi
```

Or set `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` in `appsettings.Development.json`
(don't commit it). Every `Executed DbCommand` line is one round trip. Report the numbers before and after a fix.
