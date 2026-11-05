import { describe, expect, it } from "vitest";
import { toApiError } from "./api";

describe("toApiError", () => {
    it("uses the ProblemDetails detail", async () => {
        const res = new Response(
            JSON.stringify({ title: "AI is not configured", detail: "Set OPENAI_API_KEY" }),
            {
                status: 503,
            },
        );

        const error = await toApiError("/api/x", res);

        expect(error.status).toBe(503);
        expect(error.message).toBe("Set OPENAI_API_KEY");
    });

    it("falls back to a generic message when the body is not JSON", async () => {
        const error = await toApiError("/api/x", new Response("boom", { status: 500 }));

        expect(error.message).toBe("API /api/x returned 500");
    });
});
