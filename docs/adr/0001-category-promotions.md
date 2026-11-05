# ADR 0001: Category promotions are computed at read time

- **Status:** Accepted
- **Date:** 2026-11-05
- **Issue:** #1 Category promotions · **Spec:** [`docs/specs/category-promotions.md`](../specs/category-promotions.md)

## Context

Marketing wants time-limited percentage discounts for a whole category ("Books -20% this week"), visible on the
shop grid and the product page, without a deploy. Rules from the spec: 1-90% off, valid on whole UTC days, at most
one promotion per category at a time, rounded to cents, never below $1.00, gift cards never discounted.

## Decision

1. **A `Promotions` table** (`Domain/Promotion.cs`, migration `AddPromotions`): `CategoryId`, `Percent`,
   `ValidFrom` and `ValidTo` as `DateOnly` (Postgres `date`), both days inclusive. Promotions are created through
   `POST /api/promotions`.
2. **Discounted prices are computed when products are read, never stored.** `ProductService` loads today's active
   promotions (one small query) and sets `ProductDto.DiscountedPrice`. "Today" is the UTC date from
   `TimeProvider`.
3. **The pricing rules are pure methods on `Promotion`** (`AppliesTo`, `ApplyTo`), unit-tested without a database.
4. **Rounding is half away from zero** (`MidpointRounding.AwayFromZero`), the way customers expect it. The legacy
   `PricingEngine` keeps its banker's rounding.
5. **"One promotion per category" is checked in `PromotionService`** before insert (overlapping date ranges → 400).

```mermaid
flowchart LR
    A["GET /api/products"] --> B[ProductService]
    B --> C["ProductRepository<br/>page of ProductDto"]
    B --> D["PromotionRepository<br/>active on today's UTC date"]
    C --> E{"promotion for<br/>product.CategoryId?"}
    D --> E
    E -- no / gift card --> F["discountedPrice = null"]
    E -- yes --> G["price × (100 - percent) / 100<br/>round half away from zero<br/>min $1.00"]
    G --> H["discountedPrice"]
```

## Alternatives considered

- **Store a discounted price on each product** (batch job or trigger when a promotion starts): fast reads, but
  prices go stale at midnight unless a job runs on time, and ending a promotion means rewriting products.
- **A `DiscountPercent` column on `Category`**: simplest, but no date window, no history, and marketing would need
  a deploy or a manual SQL update to schedule a promotion.
- **A Postgres exclusion constraint for overlaps** (`btree_gist`): the strongest guarantee, but needs an extension
  and gives worse error messages. Not worth it for a handful of promotions created by one team.

## Consequences

- Promotions start and end exactly at UTC midnight without any job, and tests can move time with `FakeTimeProvider`.
- Every product read costs one extra small query (active promotions); fine for our catalogue size.
- Two concurrent `POST /api/promotions` for the same category could both pass the overlap check. Acceptable today;
  revisit with an exclusion constraint if promotions are ever created automatically.
- **Checkout does not apply promotions yet**: orders are priced by `Legacy/PricingEngine`, so the shop can show a
  lower price than the order charges. Follow-up issue required before marketing announces a promotion.
- `POST /api/promotions` has no authorization, like every write endpoint in the API today.
