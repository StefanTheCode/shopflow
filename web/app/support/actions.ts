"use server";

import { ApiError, askSupport, type SupportAnswer } from "@/lib/api";

export type AskState = { question?: string; result?: SupportAnswer; error?: string };

export async function ask(_previous: AskState, formData: FormData): Promise<AskState> {
    // A click on an example chip submits its text as "example"; otherwise use the text box.
    const question = String(formData.get("example") || formData.get("question") || "").trim();
    if (question.length < 3) {
        return { error: "Please type a question." };
    }

    try {
        return { question, result: await askSupport(question) };
    } catch (error) {
        return {
            question,
            error: error instanceof ApiError ? error.message : "Something went wrong. Try again.",
        };
    }
}
