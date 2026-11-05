import Link from "next/link";
import { Suspense } from "react";
import { PriceTag } from "@/components/PriceTag";
import { getProduct } from "@/lib/api";

async function ProductDetails({ params }: { params: Promise<{ id: string }> }) {
    const { id } = await params;
    const product = await getProduct(id);

    return (
        <article className="rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
            {product.categoryId !== null ? (
                <Link
                    href={`/categories/${product.categoryId}`}
                    className="text-xs font-semibold uppercase tracking-wide text-violet-600 hover:text-violet-800"
                >
                    {product.categoryName}
                </Link>
            ) : (
                <span className="text-xs font-semibold uppercase tracking-wide text-violet-600">Other</span>
            )}
            <h1 className="mt-2 text-3xl font-bold tracking-tight">{product.name}</h1>
            <p className="mt-4 max-w-2xl text-slate-600">{product.description}</p>
            <div className="mt-8 flex items-center gap-6">
                <PriceTag
                    price={product.price}
                    discountedPrice={product.discountedPrice}
                    className="text-3xl"
                />
                <span className={product.stock > 5 ? "text-sm text-emerald-600" : "text-sm text-amber-600"}>
                    {product.stock > 5 ? "In stock" : `Only ${product.stock} left`}
                </span>
            </div>
        </article>
    );
}

export default function ProductPage({ params }: { params: Promise<{ id: string }> }) {
    return (
        <div className="space-y-6">
            <Link href="/" className="text-sm text-slate-500 hover:text-slate-900">
                &larr; All products
            </Link>
            <Suspense fallback={<p className="text-slate-500">Loading product...</p>}>
                <ProductDetails params={params} />
            </Suspense>
        </div>
    );
}
