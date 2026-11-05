import Link from "next/link";
import { notFound } from "next/navigation";
import { Suspense } from "react";
import { ProductCard } from "@/components/ProductCard";
import { getCategories, getCategoryProducts } from "@/lib/api";

async function CategoryProducts({ params }: { params: Promise<{ id: string }> }) {
    const { id } = await params;
    const category = (await getCategories()).find((c) => String(c.id) === id);
    if (!category) {
        notFound();
    }

    const products = await getCategoryProducts(category.id);

    return (
        <div className="space-y-6">
            <div>
                <h1 className="text-3xl font-bold tracking-tight">{category.name}</h1>
                <p className="text-slate-600">
                    {products.length} {products.length === 1 ? "product" : "products"}
                </p>
            </div>
            {products.length === 0 ? (
                <p className="text-slate-500">No products in this category yet.</p>
            ) : (
                <ul className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
                    {products.map((product) => (
                        <li key={product.id}>
                            <ProductCard product={product} />
                        </li>
                    ))}
                </ul>
            )}
        </div>
    );
}

export default function CategoryPage({ params }: { params: Promise<{ id: string }> }) {
    return (
        <div className="space-y-6">
            <Link href="/" className="text-sm text-slate-500 hover:text-slate-900">
                &larr; All products
            </Link>
            <Suspense fallback={<p className="text-slate-500">Loading category...</p>}>
                <CategoryProducts params={params} />
            </Suspense>
        </div>
    );
}
