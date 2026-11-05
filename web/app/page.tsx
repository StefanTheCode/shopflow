import Link from "next/link";
import { Suspense } from "react";
import { getProductCount, getProducts } from "@/lib/api";
import { formatPrice } from "@/lib/format";

async function ProductGrid({ searchParams }: { searchParams: Promise<{ q?: string }> }) {
    const { q } = await searchParams;
    const { items } = await getProducts();

    // Keyword search: name must contain the query (case-insensitive).
    const query = (q ?? "").trim().toLowerCase();
    const products = query ? items.filter((p) => p.name.toLowerCase().includes(query)) : items;

    if (products.length === 0) {
        return <p className="text-slate-500">No products match &quot;{q}&quot;.</p>;
    }

    return (
        <ul className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {products.map((product) => (
                <li key={product.id}>
                    <Link
                        href={`/products/${product.id}`}
                        className="flex h-full flex-col rounded-xl border border-slate-200 bg-white p-5 shadow-sm transition hover:border-violet-300 hover:shadow"
                    >
                        <span className="text-xs font-semibold uppercase tracking-wide text-violet-600">
                            {product.categoryName ?? "Other"}
                        </span>
                        <span className="mt-1 text-lg font-semibold">{product.name}</span>
                        <span className="mt-2 flex-1 text-sm text-slate-600">{product.description}</span>
                        <span className="mt-4 text-xl font-bold">{formatPrice(product.price)}</span>
                    </Link>
                </li>
            ))}
        </ul>
    );
}

async function ProductCount() {
    const count = await getProductCount();
    return <span className="text-slate-500"> · {count} products</span>;
}

export default function Home({ searchParams }: { searchParams: Promise<{ q?: string }> }) {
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
                <form className="flex gap-2" action="/">
                    <input
                        name="q"
                        placeholder="Search products..."
                        className="w-64 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-violet-500"
                    />
                    <button className="rounded-lg bg-violet-600 px-4 py-2 text-sm font-semibold text-white hover:bg-violet-700">
                        Search
                    </button>
                </form>
            </div>
            <Suspense fallback={<p className="text-slate-500">Loading products...</p>}>
                <ProductGrid searchParams={searchParams} />
            </Suspense>
        </div>
    );
}
