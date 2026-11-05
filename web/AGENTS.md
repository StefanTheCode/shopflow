<!-- BEGIN:nextjs-agent-rules -->

## This is NOT the Next.js you know

This version has breaking changes — APIs, conventions, and file structure may all differ from your training data. Read the relevant guide in `node_modules/next/dist/docs/` (resolved from this file's directory; in monorepos the `next` package may not be visible from the repo root) before writing any code. Heed deprecation notices.

This block is written and re-added by `next dev` — verify at `node_modules/next/dist/server/lib/generate-agent-files.js`. Removing it from a diff only re-creates the uncommitted change; committing it with your work keeps the tree clean.

<!-- END:nextjs-agent-rules -->

# ShopFlow web - conventions

Next.js 16 App Router, React 19, TypeScript strict, Tailwind 4. `cacheComponents` is on (see `next.config.ts`).

## Pages and data

- Pages are server components. Add `"use client"` only for real interactivity (state, event handlers), never just to fetch data.
- `params` and `searchParams` are Promises: `const { id } = await params`.
- With `cacheComponents`, anything that awaits uncached data (`fetch`, `params`, `searchParams`) must render inside `<Suspense>`. Pattern: the page stays sync, an async child component does the awaiting, the page wraps it in `<Suspense fallback={...}>`.
- All calls to the API go through typed functions in `lib/api.ts`. No `fetch` in pages or components.
- Shop filters live in the URL (`?q=`, `?category=`) so links are shareable and the server can render them.

## Formatting and UI

- Prices: always `formatPrice()` from `lib/format.ts`. Dates: `formatDate()`.
- Styling: Tailwind utility classes only, no CSS modules or inline styles. Look at existing pages for the palette (slate + violet accents, rounded-xl cards).
- Use `next/link` for internal links.

## Checks

- `npm run lint`, `npm test` (vitest), `npx tsc --noEmit`, `npm run build`.
- Pure logic (formatting, sorting, filtering) goes in `lib/` with a `*.test.ts` next to it.
