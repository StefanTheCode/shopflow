"use client";

import { useActionState } from "react";
import { generateCopy, type CopyState } from "./actions";

const initialState: CopyState = {};

export function CopyGenerator({ productId }: { productId: number }) {
    const [state, formAction, pending] = useActionState(generateCopy.bind(null, productId), initialState);

    return (
        <section className="rounded-2xl border border-violet-200 bg-violet-50/60 p-6">
            <div className="flex flex-wrap items-center justify-between gap-4">
                <div>
                    <h2 className="text-lg font-semibold">AI copywriter</h2>
                    <p className="text-sm text-slate-600">
                        Generate a headline, a description and search tags for this product.
                    </p>
                </div>
                <form action={formAction}>
                    <button
                        disabled={pending}
                        className="rounded-lg bg-violet-600 px-4 py-2 text-sm font-semibold text-white hover:bg-violet-700 disabled:opacity-60"
                    >
                        {pending ? "Writing..." : "Generate copy"}
                    </button>
                </form>
            </div>

            {state.error && (
                <p role="alert" className="mt-4 text-sm text-red-600">
                    {state.error}
                </p>
            )}

            {state.copy && (
                <div className="mt-6 space-y-3 rounded-xl bg-white p-5 shadow-sm">
                    <h3 className="text-2xl font-bold tracking-tight">{state.copy.headline}</h3>
                    <p className="text-slate-700">{state.copy.description}</p>
                    <ul className="flex flex-wrap gap-2">
                        {state.copy.tags.map((tag) => (
                            <li
                                key={tag}
                                className="rounded-full bg-violet-100 px-3 py-1 text-xs font-medium text-violet-700"
                            >
                                #{tag}
                            </li>
                        ))}
                    </ul>
                </div>
            )}
        </section>
    );
}
