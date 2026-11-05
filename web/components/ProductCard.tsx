import Link from "next/link";
import { PriceTag } from "@/components/PriceTag";
import type { Product } from "@/lib/api";

export function ProductCard({ product, isNew = false }: { product: Product; isNew?: boolean }) {
    return (
        <Link
            href={`/products/${product.id}`}
            className="flex h-full flex-col rounded-xl border border-slate-200 bg-white p-5 shadow-sm transition hover:border-violet-300 hover:shadow"
        >
            <span className="flex items-center justify-between">
                <span className="text-xs font-semibold uppercase tracking-wide text-violet-600">
                    {product.categoryName ?? "Other"}
                </span>
                {isNew && (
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
    );
}
