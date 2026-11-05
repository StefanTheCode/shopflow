import { describe, expect, it } from "vitest";
import type { Product } from "./api";
import { parseSort, sortProducts } from "./sort";

function product(id: number, price: number, discountedPrice: number | null = null): Product {
    return {
        id,
        name: `Product ${id}`,
        description: "",
        price,
        stock: 10,
        categoryId: 1,
        categoryName: "Home",
        discountedPrice,
    };
}

const products = [product(1, 50), product(2, 10), product(3, 30)];

describe("sortProducts", () => {
    it("sorts by price, low to high", () => {
        expect(sortProducts(products, "price-asc").map((p) => p.id)).toEqual([2, 3, 1]);
    });

    it("sorts by price, high to low", () => {
        expect(sortProducts(products, "price-desc").map((p) => p.id)).toEqual([1, 3, 2]);
    });

    it("uses the discounted price when there is one", () => {
        const withDiscount = [product(1, 50, 5), product(2, 10)];
        expect(sortProducts(withDiscount, "price-asc").map((p) => p.id)).toEqual([1, 2]);
    });

    it("keeps the original order without a sort and never mutates the input", () => {
        expect(sortProducts(products, undefined)).toBe(products);
        sortProducts(products, "price-desc");
        expect(products.map((p) => p.id)).toEqual([1, 2, 3]);
    });
});

describe("parseSort", () => {
    it("accepts only the known values", () => {
        expect(parseSort("price-asc")).toBe("price-asc");
        expect(parseSort("price-desc")).toBe("price-desc");
        expect(parseSort("name")).toBeUndefined();
        expect(parseSort(undefined)).toBeUndefined();
    });
});
