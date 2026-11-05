# Spec: Category promotions (issue #1)

## Goal

Marketing wants to run time-limited discounts for a whole category ("Books -20% this week")
without a deploy. Shoppers see the discount on the shop grid and on the product page.

## Business rules

1. A promotion is a percent off (1-90) for exactly one category.
2. A promotion is valid from `validFrom` to `validTo`, both days inclusive, as UTC dates.
3. A category has at most one active promotion: promotions for the same category must not overlap.
4. Discounted price = price × (100 - percent) / 100, rounded to 2 decimals (half away from zero).
5. The discounted price is never below $1.00. A product that already costs $1.00 or less keeps its price.
6. Products without a category (gift cards) are never discounted.
7. Products expose `discountedPrice`: the price after today's promotion, or `null` when there is none.

## Edge cases

- `validTo` before `validFrom` → 400.
- Unknown category → 400.
- The overlap check is per category: Books and Home can run promotions at the same time.
- A promotion that starts tomorrow changes nothing today; one that ended yesterday neither.
- "Today" is the UTC date from `TimeProvider`, not the server's local time.

## Acceptance criteria

1. A 20% promotion for Books makes "Clean Code in C#" ($39.90) cost $31.92.
2. Discounted prices round to 2 decimals, half away from zero: $12.45 at 10% off → $11.21.
3. A 90% promotion on a $2.00 product gives $1.00, not $0.20.
4. Products without a category and products in other categories are never discounted.
5. A promotion applies from `validFrom` to `validTo` inclusive (UTC dates) and not outside that window.
6. `POST /api/promotions` creates a promotion (201 + the promotion), `GET /api/promotions` lists them.
7. Creating a promotion that overlaps an existing one for the same category returns 400.
8. `GET /api/products` and `GET /api/products/{id}` return `discountedPrice` (`null` when no promotion is active).
9. The shop grid and the product page show the old price struck through, the new price and a "-20%" badge.

## Plan - 3 vertical slices

**Slice 1 - Promotions API.** `Domain/Promotion.cs` (rules 2, 4, 5, 6 as pure methods), EF Core mapping + migration
`AddPromotions`, `IPromotionRepository`, `PromotionService`, `PromotionsController` (GET, POST).
Tests: unit tests for criteria 1-5, integration tests for 6-7.

**Slice 2 - Discounted prices on products.** `ProductDto.DiscountedPrice` filled in the list and the details endpoint
from today's active promotions. Tests: integration tests for criterion 8.

**Slice 3 - Web.** Price block (old price struck through, new price, badge) on the shop grid and the product page,
`discountLabel()` in `lib/format.ts` + vitest. Check criterion 9 in the browser.

## Not in scope

- Applying promotions at checkout (`PricingEngine`) - separate issue.
- Editing or deleting promotions, an admin UI for promotions.
- Authentication / authorization for `POST /api/promotions` (the API has no auth yet).
