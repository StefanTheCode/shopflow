import { describe, expect, it } from "vitest";
import { discountLabel, formatDate, formatPrice } from "./format";

describe("formatPrice", () => {
    it("prefixes the dollar sign", () => {
        expect(formatPrice(50)).toBe("$50");
    });
});

describe("discountLabel", () => {
    it("shows the percent off as a negative badge", () => {
        expect(discountLabel(100, 80)).toBe("-20%");
    });

    it("rounds to a whole percent when the price was rounded to cents", () => {
        expect(discountLabel(39.9, 31.92)).toBe("-20%");
        expect(discountLabel(12.45, 11.21)).toBe("-10%");
    });
});

describe("formatDate", () => {
    it("formats an ISO date for humans", () => {
        expect(formatDate("2026-03-15T10:00:00Z")).toBe("Mar 15, 2026");
    });
});
