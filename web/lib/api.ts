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

export type ProductSearchResult = {
    product: Product;
    similarity: number;
};

export type ProductCopy = {
    headline: string;
    description: string;
    tags: string[];
};

export type SupportSource = {
    number: number;
    document: string;
    section: string;
    excerpt: string;
};

export type SupportAnswer = {
    answer: string;
    sources: SupportSource[];
};

export type PendingApproval = {
    requestId: string;
    tool: string;
    arguments: Record<string, unknown> | null;
};

export type AgentTurn = {
    conversationId: string;
    reply: string;
    approvals: PendingApproval[];
};

// Non-2xx response from the API. The message is the ProblemDetails "detail" when the API sends one.
export class ApiError extends Error {
    readonly status: number;

    constructor(status: number, message: string) {
        super(message);
        this.status = status;
    }
}

export async function toApiError(path: string, res: Response): Promise<ApiError> {
    const problem = (await res.json().catch(() => null)) as { title?: string; detail?: string } | null;
    return new ApiError(
        res.status,
        problem?.detail ?? problem?.title ?? `API ${path} returned ${res.status}`,
    );
}

async function get<T>(path: string): Promise<T> {
    const res = await fetch(`${API_URL}${path}`, { cache: "no-store" });
    if (!res.ok) {
        throw await toApiError(path, res);
    }
    return (await res.json()) as T;
}

async function post<T>(path: string, body?: unknown): Promise<T> {
    const res = await fetch(`${API_URL}${path}`, {
        method: "POST",
        headers: body === undefined ? undefined : { "Content-Type": "application/json" },
        body: body === undefined ? undefined : JSON.stringify(body),
        cache: "no-store",
    });
    if (!res.ok) {
        throw await toApiError(path, res);
    }
    return (await res.json()) as T;
}

export function getProducts(): Promise<PagedResult<Product>> {
    return get<PagedResult<Product>>("/api/products?page=1&pageSize=100");
}

export function semanticSearch(q: string, take = 6): Promise<ProductSearchResult[]> {
    return get<ProductSearchResult[]>(
        `/api/products/semantic-search?q=${encodeURIComponent(q)}&take=${take}`,
    );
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

export function generateProductCopy(id: number): Promise<ProductCopy> {
    return post<ProductCopy>(`/api/ai/products/${id}/copy`);
}

export function askSupport(question: string): Promise<SupportAnswer> {
    return post<SupportAnswer>("/api/support/ask", { question });
}

export function sendAgentMessage(conversationId: string | null, message: string): Promise<AgentTurn> {
    return post<AgentTurn>("/api/support/agent", { conversationId, message });
}

export function decideAgentApproval(
    conversationId: string,
    requestId: string,
    approved: boolean,
): Promise<AgentTurn> {
    return post<AgentTurn>("/api/support/agent/approvals", { conversationId, requestId, approved });
}
