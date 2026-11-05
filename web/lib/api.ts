// Server-side API client for the ShopFlow backend (ProductsApi).
const API_URL = process.env.API_URL ?? "http://localhost:5080";

export type Product = {
    id: number;
    name: string;
    description: string;
    price: number;
    stock: number;
    categoryName: string | null;
    categoryId: number | null;
    // Price after today's category promotion, null when there is none.
    discountedPrice: number | null;
};

export type Category = {
    id: number;
    name: string;
    productCount: number;
};

export type LowStockProduct = {
    id: number;
    name: string;
    categoryName: string | null;
    stock: number;
};

export type PagedResult<T> = {
    items: T[];
    page: number;
    pageSize: number;
    totalCount: number;
};

export type OrderLine = {
    productId: number;
    productName: string;
    quantity: number;
    unitPrice: number;
    lineTotal: number;
};

export type Order = {
    id: number;
    customerEmail: string;
    createdAtUtc: string;
    subtotal: number;
    shippingCost: number;
    total: number;
    lines: OrderLine[];
};

async function request(path: string): Promise<Response> {
    const res = await fetch(`${API_URL}${path}`, { cache: "no-store" });
    if (!res.ok) {
        throw new Error(`API ${path} returned ${res.status}`);
    }
    return res;
}

async function get<T>(path: string): Promise<T> {
    const res = await request(path);
    return (await res.json()) as T;
}

export type ProductFilter = {
    categoryId?: number;
};

export function getProducts({ categoryId }: ProductFilter = {}): Promise<PagedResult<Product>> {
    const query = new URLSearchParams({ page: "1", pageSize: "100" });
    if (categoryId !== undefined) {
        query.set("categoryId", String(categoryId));
    }
    return get<PagedResult<Product>>(`/api/products?${query}`);
}

// Ids of products added in the last `days` days (drives the "New" badge).
export async function getNewProductIds(days = 30): Promise<Set<number>> {
    const products = await get<Product[]>(`/api/products/new?days=${days}`);
    return new Set(products.map((p) => p.id));
}

// Products with stock at or below the threshold, lowest stock first.
export function getLowStockProducts(threshold: number): Promise<LowStockProduct[]> {
    return get<LowStockProduct[]>(`/api/products/low-stock?threshold=${threshold}`);
}

export function getProductCount(): Promise<number> {
    return get<number>("/api/products/count");
}

export function getProduct(id: string): Promise<Product> {
    return get<Product>(`/api/products/${id}`);
}

export function getCategories(): Promise<Category[]> {
    return get<Category[]>("/api/categories");
}

export function getCategoryProducts(categoryId: number): Promise<Product[]> {
    return get<Product[]>(`/api/categories/${categoryId}/products`);
}

export function getOrders(): Promise<Order[]> {
    return get<Order[]>("/api/orders");
}

// All orders as CSV (OrderId, CreatedAtUtc, CustomerEmail, Items, Subtotal, ShippingCost, Total).
export async function getOrdersCsv(): Promise<string> {
    const res = await request("/api/orders/export.csv");
    return res.text();
}
