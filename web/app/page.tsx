import Link from "next/link";
import { Suspense } from "react";
import { ApiError, getProductCount, getProducts, semanticSearch, type Product } from "@/lib/api";
import { formatPrice } from "@/lib/format";

type ShopSearchParams = Promise<{ q?: string; smart?: string }>;

function ProductCard({ product, similarity }: { product: Product; similarity?: number }) {
    return (
        <li>
            <Link
                href={`/products/${product.id}`}
                className="flex h-full flex-col rounded-xl border border-slate-200 bg-white p-5 shadow-sm transition hover:border-violet-300 hover:shadow"
            >
                <span className="flex items-center justify-between text-xs font-semibold uppercase tracking-wide text-violet-600">
                    {product.categoryName ?? "Other"}
                    {similarity !== undefined && (
                        <span className="rounded-full bg-violet-100 px-2 py-0.5 font-mono normal-case text-violet-700">
                            similarity {similarity.toFixed(2)}
                        </span>
                    )}
                </span>
                <span className="mt-1 text-lg font-semibold">{product.name}</span>
                <span className="mt-2 flex-1 text-sm text-slate-600">{product.description}</span>
                <span className="mt-4 text-xl font-bold">{formatPrice(product.price)}</span>
            </Link>
        </li>
    );
}

const gridClass = "grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3";

// Smart search: the API embeds the query and asks Postgres (pgvector) for the nearest products.
async function SemanticResults({ query }: { query: string }) {
    const hits = await semanticSearch(query).catch((error: unknown) =>
        error instanceof ApiError ? error : new ApiError(500, "Smart search failed."),
    );

    if (hits instanceof ApiError) {
        return (
            <p role="alert" className="text-red-600">
                Smart search is unavailable: {hits.message}
            </p>
        );
    }

    return (
        <ul className={gridClass}>
            {hits.map((hit) => (
                <ProductCard key={hit.product.id} product={hit.product} similarity={hit.similarity} />
            ))}
        </ul>
    );
}

async function ProductGrid({ searchParams }: { searchParams: ShopSearchParams }) {
    const { q, smart } = await searchParams;
    const query = (q ?? "").trim();

    if (query && smart === "1") {
        return <SemanticResults query={query} />;
    }

    // Keyword search: name must contain the query (case-insensitive).
    const { items } = await getProducts();
    const products = query ? items.filter((p) => p.name.toLowerCase().includes(query.toLowerCase())) : items;

    if (products.length === 0) {
        return (
            <p className="text-slate-500">
                No products match &quot;{q}&quot;. Try Smart search - it searches by meaning.
            </p>
        );
    }

    return (
        <ul className={gridClass}>
            {products.map((product) => (
                <ProductCard key={product.id} product={product} />
            ))}
        </ul>
    );
}

async function ProductCount() {
    const count = await getProductCount();
    return <span className="text-slate-500"> · {count} products</span>;
}

function SearchForm({ q = "", smart = false }: { q?: string; smart?: boolean }) {
    return (
        <form className="flex flex-wrap items-center gap-3" action="/">
            <input
                name="q"
                defaultValue={q}
                placeholder="Search products..."
                className="w-64 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-violet-500"
            />
            <label className="flex items-center gap-2 text-sm font-medium text-slate-600">
                <input
                    type="checkbox"
                    name="smart"
                    value="1"
                    defaultChecked={smart}
                    className="accent-violet-600"
                />
                Smart search
            </label>
            <button className="rounded-lg bg-violet-600 px-4 py-2 text-sm font-semibold text-white hover:bg-violet-700">
                Search
            </button>
        </form>
    );
}

async function SearchFormWithParams({ searchParams }: { searchParams: ShopSearchParams }) {
    const { q, smart } = await searchParams;
    return <SearchForm q={q} smart={smart === "1"} />;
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
                <Suspense fallback={<SearchForm />}>
                    <SearchFormWithParams searchParams={searchParams} />
                </Suspense>
            </div>
            <Suspense fallback={<p className="text-slate-500">Loading products...</p>}>
                <ProductGrid searchParams={searchParams} />
            </Suspense>
        </div>
    );
}
