import Link from "next/link";
import { Suspense } from "react";
import { PriceTag } from "@/components/PriceTag";
import { getCategories, getNewProductIds, getProductCount, getProducts } from "@/lib/api";

type ShopSearchParams = Promise<{ q?: string; category?: string }>;

function parseCategoryId(value: string | undefined): number | undefined {
    const id = Number(value);
    return Number.isInteger(id) && id > 0 ? id : undefined;
}

function shopHref(q: string | undefined, categoryId: number | undefined): string {
    const params = new URLSearchParams();
    if (categoryId !== undefined) {
        params.set("category", String(categoryId));
    }
    if (q) {
        params.set("q", q);
    }
    const query = params.toString();
    return query ? `/?${query}` : "/";
}

async function ProductGrid({ searchParams }: { searchParams: ShopSearchParams }) {
    const { q, category } = await searchParams;
    const [{ items }, newIds] = await Promise.all([
        getProducts({ categoryId: parseCategoryId(category) }),
        getNewProductIds(),
    ]);

    // Keyword search: name must contain the query (case-insensitive).
    const query = (q ?? "").trim().toLowerCase();
    const products = query ? items.filter((p) => p.name.toLowerCase().includes(query)) : items;

    if (products.length === 0) {
        return (
            <p className="text-slate-500">
                {query ? <>No products match &quot;{q}&quot;.</> : "No products in this category yet."}
            </p>
        );
    }

    return (
        <ul className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {products.map((product) => (
                <li key={product.id}>
                    <Link
                        href={`/products/${product.id}`}
                        className="flex h-full flex-col rounded-xl border border-slate-200 bg-white p-5 shadow-sm transition hover:border-violet-300 hover:shadow"
                    >
                        <span className="flex items-center justify-between">
                            <span className="text-xs font-semibold uppercase tracking-wide text-violet-600">
                                {product.categoryName ?? "Other"}
                            </span>
                            {newIds.has(product.id) && (
                                <span className="rounded-full bg-emerald-100 px-2 py-0.5 text-xs font-semibold text-emerald-700">
                                    New
                                </span>
                            )}
                        </span>
                        <span className="mt-1 text-lg font-semibold">{product.name}</span>
                        <span className="mt-2 flex-1 text-sm text-slate-600">{product.description}</span>
                        <PriceTag
                            price={product.price}
                            discountedPrice={product.discountedPrice}
                            className="mt-4 text-xl"
                        />
                    </Link>
                </li>
            ))}
        </ul>
    );
}

async function CategoryChips({ searchParams }: { searchParams: ShopSearchParams }) {
    const { q, category } = await searchParams;
    const activeId = parseCategoryId(category);
    const categories = await getCategories();

    const chips = [{ id: undefined, name: "All" }, ...categories];

    return (
        <nav aria-label="Categories" className="flex flex-wrap gap-2">
            {chips.map((chip) => {
                const active = chip.id === activeId;
                return (
                    <Link
                        key={chip.id ?? "all"}
                        href={shopHref(q, chip.id)}
                        aria-current={active ? "page" : undefined}
                        className={
                            active
                                ? "rounded-full bg-violet-600 px-4 py-1.5 text-sm font-semibold text-white"
                                : "rounded-full border border-slate-300 bg-white px-4 py-1.5 text-sm font-medium text-slate-600 hover:border-violet-400 hover:text-slate-900"
                        }
                    >
                        {chip.name}
                    </Link>
                );
            })}
        </nav>
    );
}

function SearchFormFields({ q, category }: { q?: string; category?: string }) {
    return (
        <form className="flex gap-2" action="/">
            {/* Keep the selected category when searching. */}
            {category && <input type="hidden" name="category" value={category} />}
            <input
                name="q"
                defaultValue={q}
                placeholder="Search products..."
                className="w-64 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-violet-500"
            />
            <button className="rounded-lg bg-violet-600 px-4 py-2 text-sm font-semibold text-white hover:bg-violet-700">
                Search
            </button>
        </form>
    );
}

async function SearchForm({ searchParams }: { searchParams: ShopSearchParams }) {
    const { q, category } = await searchParams;
    return <SearchFormFields q={q} category={category} />;
}

async function ProductCount() {
    const count = await getProductCount();
    return <span className="text-slate-500"> · {count} products</span>;
}

export default function Home({ searchParams }: { searchParams: ShopSearchParams }) {
    return (
        <div className="space-y-8">
            <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
                <div>
                    <h1 className="text-3xl font-bold tracking-tight">
                        Products
                        <Suspense fallback={null}>
                            <ProductCount />
                        </Suspense>
                    </h1>
                    <p className="text-slate-600">
                        Everything a developer needs on the desk - and on the trail.
                    </p>
                </div>
                <Suspense fallback={<SearchFormFields />}>
                    <SearchForm searchParams={searchParams} />
                </Suspense>
            </div>
            <Suspense fallback={<div className="h-9" />}>
                <CategoryChips searchParams={searchParams} />
            </Suspense>
            <Suspense fallback={<p className="text-slate-500">Loading products...</p>}>
                <ProductGrid searchParams={searchParams} />
            </Suspense>
        </div>
    );
}
