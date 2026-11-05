import { describe, expect, it } from "vitest";
import { stockStatus } from "./stock";

describe("stockStatus", () => {
    it("is critical at 5 or fewer items", () => {
        expect(stockStatus(0)).toBe("critical");
        expect(stockStatus(5)).toBe("critical");
    });

    it("is low from 6 to 10 items", () => {
        expect(stockStatus(6)).toBe("low");
        expect(stockStatus(10)).toBe("low");
    });

    it("is ok above 10 items", () => {
        expect(stockStatus(11)).toBe("ok");
    });
});
