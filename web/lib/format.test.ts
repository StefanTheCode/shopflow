import { describe, expect, it } from "vitest";
import { formatDate, formatPrice } from "./format";

describe("formatPrice", () => {
    it("formats whole dollars with cents", () => {
        expect(formatPrice(50)).toBe("$50.00");
    });

    it("pads a single decimal", () => {
        expect(formatPrice(39.9)).toBe("$39.90");
    });

    it("adds thousands separators", () => {
        expect(formatPrice(1000)).toBe("$1,000.00");
    });

    it("formats zero", () => {
        expect(formatPrice(0)).toBe("$0.00");
    });
});

describe("formatDate", () => {
    it("formats an ISO date for humans", () => {
        expect(formatDate("2026-03-15T10:00:00Z")).toBe("Mar 15, 2026");
    });
});
