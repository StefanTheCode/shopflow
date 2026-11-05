import type { Product } from "@/lib/api";

export type ProductSort = "price-asc" | "price-desc";

export const SORT_OPTIONS: { value: ProductSort | ""; label: string }[] = [
    { value: "", label: "Featured" },
    { value: "price-asc", label: "Price: low to high" },
    { value: "price-desc", label: "Price: high to low" },
];

export function parseSort(value: string | undefined): ProductSort | undefined {
    return value === "price-asc" || value === "price-desc" ? value : undefined;
}

// Sorts by the price the customer pays (the discounted price during a promotion).
// Returns a new array; products with the same price keep their order.
export function sortProducts(products: Product[], sort: ProductSort | undefined): Product[] {
    if (!sort) {
        return products;
    }
    const direction = sort === "price-asc" ? 1 : -1;
    return [...products].sort((a, b) => direction * (effectivePrice(a) - effectivePrice(b)));
}

function effectivePrice(product: Product): number {
    return product.discountedPrice ?? product.price;
}
