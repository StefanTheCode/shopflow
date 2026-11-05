# Spec: Low-stock alerts (issue #3)

## Goal

The shop team finds out that a product sold out when customers complain. They want the admin page to show which
products are running low, so they can reorder in time.

## Business rules

1. A product is "low on stock" when its stock is **at or below** the threshold.
2. The default threshold is 5 items. The admin can pick another threshold (0-1000) with `?threshold=` on the
   admin page.
3. The list is ordered by stock, lowest first; equal stock is ordered by product name.
4. Every product counts, including products without a category (gift cards).
5. The list is read-only - reordering stock is out of scope.

## Edge cases

- Threshold 0 shows only sold-out products (stock 0).
- Threshold below 0 or above 1000 → 400 from the API; the admin page falls back to 5 for anything it can't parse.
- No product at or below the threshold → the API returns `[]`, the panel shows an empty state, not an error.
- A product that is exactly at the threshold is included (5 with threshold 5).

## Acceptance criteria

1. `GET /api/products/low-stock` (default threshold 5) returns Coffee Grinder (2), USB-C Dock (3), Camping Stove (4)
   in that order, each with `id`, `name`, `categoryName` and `stock`.
2. `GET /api/products/low-stock?threshold=3` returns Coffee Grinder (2) and USB-C Dock (3) - stock equal to the
   threshold is included.
3. `GET /api/products/low-stock?threshold=1` returns `[]` with 200.
4. `GET /api/products/low-stock?threshold=-1` and `?threshold=1001` return 400.
5. `/admin` shows a "Low stock" panel above the product table with one row per low-stock product and a red stock
   badge (amber when the stock is between 6 and 10, for higher thresholds).
6. `/admin?threshold=1` shows the empty state "Nothing at or below 1 in stock."

## Plan - 2 vertical slices

**Slice 1 - API.** `LowStockProductDto` in `Contracts/ProductContracts.cs` (only what the panel needs - no prices),
`ProductRepository.GetLowStockAsync` (projection, `AsNoTracking`), `ProductService.GetLowStockAsync` (validates
0-1000), `ProductsController` `GET /api/products/low-stock`. Tests: `LowStockEndpointsTests` (new file) for
criteria 1-4.

**Slice 2 - Admin panel.** `getLowStockProducts(threshold)` in `web/lib/api.ts`, `parseThreshold()` in
`web/lib/low-stock.ts` + vitest, "Low stock" panel on `web/app/admin/page.tsx` reading `?threshold=` inside
`<Suspense>`, reusing the stock badge. Check criteria 5-6 in the browser (Playwright).

## Not in scope

- Email or Slack notifications, scheduled checks.
- A per-product threshold or editing stock from the panel.
- Authentication for the admin page (the whole admin area has none yet).
