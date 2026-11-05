"use server";

import { ApiError, generateProductCopy, type ProductCopy } from "@/lib/api";

export type CopyState = { copy?: ProductCopy; error?: string };

// Server Action: runs on the Next.js server, calls the .NET API and returns only what the UI renders.
// Used with useActionState - the previous state and the form data are not needed here.
export async function generateCopy(productId: number): Promise<CopyState> {
    try {
        return { copy: await generateProductCopy(productId) };
    } catch (error) {
        return { error: error instanceof ApiError ? error.message : "Something went wrong. Try again." };
    }
}
