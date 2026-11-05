"use client";

export default function ProductError({
    error,
    reset,
}: {
    error: Error & { digest?: string };
    reset: () => void;
}) {
    return (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 p-8">
            <h2 className="text-xl font-semibold text-rose-700">Something went wrong</h2>
            <p className="mt-2 text-sm text-rose-600">
                We couldn&apos;t load this product. Please try again.
            </p>
            {error.digest && <p className="mt-2 font-mono text-xs text-rose-400">Error id: {error.digest}</p>}
            <button
                onClick={reset}
                className="mt-4 rounded-lg bg-rose-600 px-4 py-2 text-sm font-semibold text-white"
            >
                Try again
            </button>
        </div>
    );
}
