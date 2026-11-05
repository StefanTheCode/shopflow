import Link from "next/link";
import { Suspense } from "react";
import { ProductCard } from "@/components/ProductCard";
import { SortSelect, SortSelectPlaceholder } from "@/components/SortSelect";
import { getCategories, getNewProductIds, getProductCount, getProducts } from "@/lib/api";
import { parseSort, sortProducts } from "@/lib/sort";

type ShopSearchParams = Promise<{ q?: string; category?: string; sort?: string }>;

function parseCategoryId(value: string | undefined): number | undefined {
    const id = Number(value);
    return Number.isInteger(id) && id > 0 ? id : undefined;
}

function shopHref(q: string | undefined, categoryId: number | undefined, sort: string | undefined): string {
    const params = new URLSearchParams();
    if (categoryId !== undefined) {
        params.set("category", String(categoryId));
    }
    if (q) {
        params.set("q", q);
    }
    if (sort) {
        params.set("sort", sort);
    }
    const query = params.toString();
    return query ? `/?${query}` : "/";
}

async function ProductGrid({ searchParams }: { searchParams: ShopSearchParams }) {
    const { q, category, sort } = await searchParams;
    const [{ items }, newIds] = await Promise.all([
        getProducts({ categoryId: parseCategoryId(category) }),
        getNewProductIds(),
    ]);

    // Keyword search: name must contain the query (case-insensitive).
    const query = (q ?? "").trim().toLowerCase();
    const matching = query ? items.filter((p) => p.name.toLowerCase().includes(query)) : items;
    const products = sortProducts(matching, parseSort(sort));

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
                    <ProductCard product={product} isNew={newIds.has(product.id)} />
                </li>
            ))}
        </ul>
    );
}

async function CategoryChips({ searchParams }: { searchParams: ShopSearchParams }) {
    const { q, category, sort } = await searchParams;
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
                        href={shopHref(q, chip.id, parseSort(sort))}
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

function SearchFormFields({ q, category, sort }: { q?: string; category?: string; sort?: string }) {
    return (
        <form className="flex gap-2" action="/">
            {/* Keep the selected category and sort order when searching. */}
            {category && <input type="hidden" name="category" value={category} />}
            {sort && <input type="hidden" name="sort" value={sort} />}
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
    const { q, category, sort } = await searchParams;
    return <SearchFormFields q={q} category={category} sort={parseSort(sort)} />;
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
            <div className="flex flex-wrap items-center justify-between gap-4">
                <Suspense fallback={<div className="h-9" />}>
                    <CategoryChips searchParams={searchParams} />
                </Suspense>
                <Suspense fallback={<SortSelectPlaceholder />}>
                    <SortSelect />
                </Suspense>
            </div>
            <Suspense fallback={<p className="text-slate-500">Loading products...</p>}>
                <ProductGrid searchParams={searchParams} />
            </Suspense>
        </div>
    );
}
