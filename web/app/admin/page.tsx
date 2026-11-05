import { Suspense } from "react";
import { getProducts } from "@/lib/api";
import { formatPrice } from "@/lib/format";
import { stockStatus } from "@/lib/stock";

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

export default function AdminPage() {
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
                fallback={<div className="h-96 animate-pulse rounded-xl border border-slate-200 bg-white" />}
            >
                <ProductsTable />
            </Suspense>
        </div>
    );
}
