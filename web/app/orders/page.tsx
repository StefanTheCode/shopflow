import { Suspense } from "react";
import { getOrders } from "@/lib/api";
import { formatDate, formatPrice } from "@/lib/format";

async function OrdersTable() {
    const orders = await getOrders();
    const latest = orders.slice(0, 50);

    return (
        <table className="w-full overflow-hidden rounded-xl border border-slate-200 bg-white text-sm shadow-sm">
            <thead className="bg-slate-100 text-left text-slate-600">
                <tr>
                    <th className="px-4 py-3">Order</th>
                    <th className="px-4 py-3">Customer</th>
                    <th className="px-4 py-3">Date</th>
                    <th className="px-4 py-3">Items</th>
                    <th className="px-4 py-3 text-right">Total</th>
                </tr>
            </thead>
            <tbody>
                {latest.map((order) => (
                    <tr key={order.id} className="border-t border-slate-100">
                        <td className="px-4 py-3 font-mono">#{order.id}</td>
                        <td className="px-4 py-3">{order.customerEmail}</td>
                        <td className="px-4 py-3">{formatDate(order.createdAtUtc)}</td>
                        <td className="px-4 py-3">{order.lines.reduce((sum, l) => sum + l.quantity, 0)}</td>
                        <td className="px-4 py-3 text-right font-semibold">{formatPrice(order.total)}</td>
                    </tr>
                ))}
            </tbody>
        </table>
    );
}

export default function OrdersPage() {
    return (
        <div className="space-y-6">
            <div className="flex items-center justify-between gap-4">
                <h1 className="text-3xl font-bold tracking-tight">Recent orders</h1>
                {/* Served by app/orders/export.csv/route.ts, which proxies the API's CSV export. */}
                <a
                    href="/orders/export.csv"
                    download
                    className="rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-700 shadow-sm hover:border-violet-400 hover:text-slate-900"
                >
                    Download CSV
                </a>
            </div>
            <Suspense fallback={<p className="text-slate-500">Loading orders...</p>}>
                <OrdersTable />
            </Suspense>
        </div>
    );
}
