import { describe, expect, it } from "vitest";
import { parseThreshold } from "./low-stock";

describe("parseThreshold", () => {
    it("defaults to 5 when there is no threshold", () => {
        expect(parseThreshold(undefined)).toBe(5);
        expect(parseThreshold("")).toBe(5);
    });

    it("accepts whole numbers from 0 to 1000", () => {
        expect(parseThreshold("0")).toBe(0);
        expect(parseThreshold("8")).toBe(8);
        expect(parseThreshold("1000")).toBe(1000);
    });

    it("falls back to 5 for anything else", () => {
        expect(parseThreshold("-1")).toBe(5);
        expect(parseThreshold("1001")).toBe(5);
        expect(parseThreshold("2.5")).toBe(5);
        expect(parseThreshold("abc")).toBe(5);
    });
});
