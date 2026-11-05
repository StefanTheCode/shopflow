import { Suspense } from "react";
import Link from "next/link";
import { getLowStockProducts, getProducts } from "@/lib/api";
import { formatPrice } from "@/lib/format";
import { parseThreshold } from "@/lib/low-stock";
import { stockStatus } from "@/lib/stock";

type AdminSearchParams = Promise<{ threshold?: string }>;

function StockBadge({ stock }: { stock: number }) {
    const status = stockStatus(stock);

    if (status === "ok") {
        return <span className="tabular-nums text-slate-700">{stock}</span>;
    }

    const styles =
        status === "critical"
            ? "bg-rose-50 text-rose-700 ring-rose-600/20"
            : "bg-amber-50 text-amber-700 ring-amber-600/20";

    return (
        <span
            className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-semibold tabular-nums ring-1 ring-inset ${styles}`}
        >
            <span className="size-1.5 rounded-full bg-current" aria-hidden="true" />
            {stock}
            <span className="sr-only">{status === "critical" ? " - critical stock" : " - low stock"}</span>
        </span>
    );
}

async function LowStockPanel({ searchParams }: { searchParams: AdminSearchParams }) {
    const threshold = parseThreshold((await searchParams).threshold);
    const products = await getLowStockProducts(threshold);

    return (
        <section
            aria-labelledby="low-stock-heading"
            className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm"
        >
            <div className="flex items-baseline justify-between gap-4">
                <h2 id="low-stock-heading" className="text-lg font-semibold">
                    Low stock
                </h2>
                <span className="text-sm text-slate-500">
                    {products.length} {products.length === 1 ? "product" : "products"} at or below {threshold}
                </span>
            </div>
            {products.length === 0 ? (
                <p className="mt-3 rounded-lg bg-emerald-50 px-4 py-3 text-sm text-emerald-700">
                    Nothing at or below {threshold} in stock.
                </p>
            ) : (
                <ul className="mt-3 divide-y divide-slate-100">
                    {products.map((p) => (
                        <li key={p.id} className="flex items-center justify-between gap-4 py-2.5 text-sm">
                            <span>
                                <Link
                                    href={`/products/${p.id}`}
                                    className="font-medium hover:text-violet-700"
                                >
                                    {p.name}
                                </Link>
                                <span className="ml-2 text-slate-500">{p.categoryName ?? "No category"}</span>
                            </span>
                            <StockBadge stock={p.stock} />
                        </li>
                    ))}
                </ul>
            )}
        </section>
    );
}

async function ProductsTable() {
    const { items } = await getProducts();

    return (
        <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
            <table className="w-full text-sm">
                <thead className="border-b border-slate-200 bg-slate-50 text-left text-xs font-semibold uppercase tracking-wide text-slate-500">
                    <tr>
                        <th scope="col" className="w-20 px-4 py-3">
                            ID
                        </th>
                        <th scope="col" className="px-4 py-3">
                            Product
                        </th>
                        <th scope="col" className="px-4 py-3">
                            Category
                        </th>
                        <th scope="col" className="px-4 py-3 text-right">
                            Price
                        </th>
                        <th scope="col" className="px-4 py-3 text-right">
                            Stock
                        </th>
                    </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                    {items.map((p) => (
                        <tr key={p.id} className="transition hover:bg-slate-50">
                            <td className="px-4 py-3 font-mono text-xs text-slate-400">#{p.id}</td>
                            <td className="px-4 py-3 font-medium text-slate-900">{p.name}</td>
                            <td className="px-4 py-3">
                                {p.categoryName ? (
                                    <span className="rounded-full bg-violet-50 px-2.5 py-0.5 text-xs font-medium text-violet-700">
                                        {p.categoryName}
                                    </span>
                                ) : (
                                    <span className="rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-medium text-slate-500">
                                        No category
                                    </span>
                                )}
                            </td>
                            <td className="px-4 py-3 text-right tabular-nums">{formatPrice(p.price)}</td>
                            <td className="px-4 py-3 text-right">
                                <StockBadge stock={p.stock} />
                            </td>
                        </tr>
                    ))}
                </tbody>
            </table>
        </div>
    );
}

export default function AdminPage({ searchParams }: { searchParams: AdminSearchParams }) {
    return (
        <div className="space-y-6">
            <div>
                <p className="text-sm font-semibold uppercase tracking-wide text-violet-600">Admin</p>
                <h1 className="text-3xl font-bold tracking-tight">Products</h1>
                <p className="mt-1 text-slate-600">
                    Every product in the catalogue. Stock badges turn amber at 10 and red at 5 items.
                </p>
            </div>
            <Suspense
                fallback={<div className="h-40 animate-pulse rounded-xl border border-slate-200 bg-white" />}
            >
                <LowStockPanel searchParams={searchParams} />
            </Suspense>
            <Suspense
                fallback={<div className="h-96 animate-pulse rounded-xl border border-slate-200 bg-white" />}
            >
                <ProductsTable />
            </Suspense>
        </div>
    );
}
