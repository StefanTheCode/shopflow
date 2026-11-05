"use client";

import { useActionState } from "react";
import { ask, type AskState } from "./actions";

const examples = [
    "Can I return opened headphones?",
    "How much is shipping for a $60 order?",
    "Do gift cards expire?",
    "Do you price match Amazon?",
];

export function SupportQuestion() {
    const [state, formAction, pending] = useActionState(ask, {} as AskState);

    return (
        <div className="space-y-6">
            <form action={formAction} className="space-y-3">
                <div className="flex gap-2">
                    <input
                        name="question"
                        placeholder="Ask about returns, shipping, warranty or gift cards..."
                        className="flex-1 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-violet-500"
                    />
                    <button
                        disabled={pending}
                        className="rounded-lg bg-violet-600 px-4 py-2 text-sm font-semibold text-white hover:bg-violet-700 disabled:opacity-60"
                    >
                        {pending ? "Thinking..." : "Ask"}
                    </button>
                </div>
                <div className="flex flex-wrap gap-2">
                    {examples.map((example) => (
                        <button
                            key={example}
                            name="example"
                            value={example}
                            disabled={pending}
                            className="rounded-full border border-slate-300 bg-white px-3 py-1 text-xs text-slate-600 hover:border-violet-400 hover:text-violet-700"
                        >
                            {example}
                        </button>
                    ))}
                </div>
            </form>

            {state.error && (
                <p role="alert" className="text-sm text-red-600">
                    {state.error}
                </p>
            )}

            {state.result && (
                <article className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
                    <p className="text-sm font-medium text-slate-500">{state.question}</p>
                    <p className="whitespace-pre-line text-lg">{state.result.answer}</p>
                    {state.result.sources.length > 0 && (
                        <ol className="space-y-2 border-t border-slate-100 pt-4">
                            {state.result.sources.map((source) => (
                                <li key={source.number} className="text-sm">
                                    <span className="mr-2 rounded bg-violet-100 px-1.5 py-0.5 font-mono text-xs text-violet-700">
                                        [{source.number}]
                                    </span>
                                    <span className="font-semibold">{source.document}</span>
                                    <span className="text-slate-500"> · {source.section}</span>
                                    <p className="mt-1 text-slate-600">{source.excerpt}</p>
                                </li>
                            ))}
                        </ol>
                    )}
                </article>
            )}
        </div>
    );
}
