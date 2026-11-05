// Stock at or below these levels gets a badge on the admin page.
export const CRITICAL_STOCK = 5;
export const LOW_STOCK = 10;

export type StockStatus = "critical" | "low" | "ok";

export function stockStatus(stock: number): StockStatus {
    if (stock <= CRITICAL_STOCK) {
        return "critical";
    }
    return stock <= LOW_STOCK ? "low" : "ok";
}
