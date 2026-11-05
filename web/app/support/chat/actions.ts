"use server";

import { ApiError, decideAgentApproval, sendAgentMessage, type AgentTurn } from "@/lib/api";

export type AgentTurnState = AgentTurn | { error: string };

export async function send(conversationId: string | null, message: string): Promise<AgentTurnState> {
    const text = message.trim();
    if (text.length === 0 || text.length > 1000) {
        return { error: "Messages must be 1-1000 characters." };
    }
    return run(() => sendAgentMessage(conversationId, text));
}

// Server Actions are public endpoints: in a real shop, check here that the user is support staff.
export async function decide(
    conversationId: string,
    requestId: string,
    approved: boolean,
): Promise<AgentTurnState> {
    return run(() => decideAgentApproval(conversationId, requestId, approved));
}

async function run(call: () => Promise<AgentTurn>): Promise<AgentTurnState> {
    try {
        return await call();
    } catch (error) {
        return { error: error instanceof ApiError ? error.message : "Something went wrong. Try again." };
    }
}
