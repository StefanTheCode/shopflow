"use client";

import { useState, useTransition } from "react";
import type { PendingApproval } from "@/lib/api";
import { decide, send, type AgentTurnState } from "./actions";

type Message = { role: "user" | "assistant" | "decision"; text: string };

const bubble: Record<Message["role"], string> = {
    user: "ml-auto bg-violet-600 text-white",
    assistant: "mr-auto bg-white border border-slate-200",
    decision: "mx-auto bg-slate-100 text-xs text-slate-600",
};

export function AgentChat() {
    const [conversationId, setConversationId] = useState<string | null>(null);
    const [messages, setMessages] = useState<Message[]>([]);
    const [approvals, setApprovals] = useState<PendingApproval[]>([]);
    const [error, setError] = useState<string | null>(null);
    const [pending, startTransition] = useTransition();

    function apply(turn: AgentTurnState) {
        if ("error" in turn) {
            setError(turn.error);
            return;
        }
        setError(null);
        setConversationId(turn.conversationId);
        setApprovals(turn.approvals);
        if (turn.reply) {
            setMessages((m) => [...m, { role: "assistant", text: turn.reply }]);
        }
    }

    function onSend(formData: FormData) {
        const text = String(formData.get("message") ?? "").trim();
        if (!text) {
            return;
        }
        setMessages((m) => [...m, { role: "user", text }]);
        startTransition(async () => apply(await send(conversationId, text)));
    }

    function onDecide(approval: PendingApproval, approved: boolean) {
        if (!conversationId) {
            return;
        }
        setApprovals([]);
        setMessages((m) => [
            ...m,
            { role: "decision", text: `${approved ? "Approved" : "Rejected"}: ${approval.tool}` },
        ]);
        startTransition(async () => apply(await decide(conversationId, approval.requestId, approved)));
    }

    return (
        <div className="space-y-4">
            <div className="flex min-h-64 flex-col gap-3 rounded-2xl border border-slate-200 bg-slate-50 p-4">
                {messages.length === 0 && (
                    <p className="m-auto text-sm text-slate-500">
                        Try: &quot;Is the USB-C dock in stock?&quot; or &quot;I want to return the keyboard
                        from order 1001&quot;
                    </p>
                )}
                {messages.map((message, i) => (
                    <p
                        key={i}
                        className={`max-w-[80%] whitespace-pre-line rounded-2xl px-4 py-2 ${bubble[message.role]}`}
                    >
                        {message.text}
                    </p>
                ))}
                {pending && <p className="mr-auto text-sm text-slate-500">The agent is working...</p>}

                {approvals.map((approval) => (
                    <div
                        key={approval.requestId}
                        className="rounded-xl border border-amber-300 bg-amber-50 p-4"
                    >
                        <p className="text-sm font-semibold text-amber-900">Approval needed</p>
                        <p className="mt-1 text-sm text-amber-900">
                            The agent wants to run <code className="font-mono">{approval.tool}</code>
                        </p>
                        <dl className="mt-3 grid grid-cols-[auto_1fr] gap-x-4 gap-y-1 text-sm">
                            {Object.entries(approval.arguments ?? {}).map(([name, value]) => (
                                <div key={name} className="contents">
                                    <dt className="font-mono text-amber-800">{name}</dt>
                                    <dd>{String(value)}</dd>
                                </div>
                            ))}
                        </dl>
                        <div className="mt-4 flex gap-2">
                            <button
                                onClick={() => onDecide(approval, true)}
                                disabled={pending}
                                className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700 disabled:opacity-60"
                            >
                                Approve
                            </button>
                            <button
                                onClick={() => onDecide(approval, false)}
                                disabled={pending}
                                className="rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-semibold hover:bg-slate-50 disabled:opacity-60"
                            >
                                Reject
                            </button>
                        </div>
                    </div>
                ))}
            </div>

            {error && (
                <p role="alert" className="text-sm text-red-600">
                    {error}
                </p>
            )}

            <form action={onSend} className="flex gap-2">
                <input
                    name="message"
                    placeholder="Ask about stock, an order or a return..."
                    className="flex-1 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-violet-500"
                />
                <button
                    disabled={pending}
                    className="rounded-lg bg-violet-600 px-4 py-2 text-sm font-semibold text-white hover:bg-violet-700 disabled:opacity-60"
                >
                    Send
                </button>
            </form>
        </div>
    );
}
