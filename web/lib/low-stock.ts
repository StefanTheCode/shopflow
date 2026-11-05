import { CRITICAL_STOCK } from "./stock";

export const DEFAULT_LOW_STOCK_THRESHOLD = CRITICAL_STOCK;
export const MAX_LOW_STOCK_THRESHOLD = 1000;

// ?threshold= from the admin page URL: a whole number 0-1000, anything else falls back to the default.
export function parseThreshold(value: string | undefined): number {
    if (value === undefined || value.trim() === "") {
        return DEFAULT_LOW_STOCK_THRESHOLD;
    }
    const threshold = Number(value);
    return Number.isInteger(threshold) && threshold >= 0 && threshold <= MAX_LOW_STOCK_THRESHOLD
        ? threshold
        : DEFAULT_LOW_STOCK_THRESHOLD;
}
