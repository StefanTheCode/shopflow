const usd = new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" });

// 39.9 -> "$39.90", 1000 -> "$1,000.00"
export function formatPrice(price: number): string {
    return usd.format(price);
}

// "-20%" for a price that went from 39.90 to 31.92.
export function discountLabel(price: number, discountedPrice: number): string {
    const percent = Math.round((1 - discountedPrice / price) * 100);
    return `-${percent}%`;
}

export function formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString("en-US", {
        year: "numeric",
        month: "short",
        day: "numeric",
    });
}
