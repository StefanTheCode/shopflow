import { describe, expect, it } from "vitest";
import { formatDate, formatPrice } from "./format";

describe("formatPrice", () => {
    it("prefixes the dollar sign", () => {
        expect(formatPrice(50)).toBe("$50");
    });
});

describe("formatDate", () => {
    it("formats an ISO date for humans", () => {
        expect(formatDate("2026-03-15T10:00:00Z")).toBe("Mar 15, 2026");
    });
});
