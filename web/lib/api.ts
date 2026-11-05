// Server-side API client for the ShopFlow backend (ProductsApi).
const API_URL = process.env.API_URL ?? "http://localhost:5080";

export type Product = {
    id: number;
    name: string;
    description: string;
    price: number;
    stock: number;
    categoryName: string | null;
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

async function get<T>(path: string): Promise<T> {
    const res = await fetch(`${API_URL}${path}`, { cache: "no-store" });
    if (!res.ok) {
        throw new Error(`API ${path} returned ${res.status}`);
    }
    return (await res.json()) as T;
}

export function getProducts(): Promise<PagedResult<Product>> {
    return get<PagedResult<Product>>("/api/products?page=1&pageSize=100");
}

export function getProductCount(): Promise<number> {
    return get<number>("/api/products/count");
}

export function getProduct(id: string): Promise<Product> {
    return get<Product>(`/api/products/${id}`);
}

export function getOrders(): Promise<Order[]> {
    return get<Order[]>("/api/orders");
}
