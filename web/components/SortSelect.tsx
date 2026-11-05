"use client";

import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { SORT_OPTIONS } from "@/lib/sort";

const selectClass =
    "rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm text-slate-700 outline-none focus:border-violet-500";

// Changes ?sort= in the URL and keeps every other parameter (q, category).
export function SortSelect() {
    const router = useRouter();
    const pathname = usePathname();
    const searchParams = useSearchParams();

    function onChange(event: React.ChangeEvent<HTMLSelectElement>) {
        const params = new URLSearchParams(searchParams);
        if (event.target.value) {
            params.set("sort", event.target.value);
        } else {
            params.delete("sort");
        }
        const query = params.toString();
        router.replace(query ? `${pathname}?${query}` : pathname, { scroll: false });
    }

    return (
        <label className="flex items-center gap-2 text-sm text-slate-600">
            Sort by
            <select value={searchParams.get("sort") ?? ""} onChange={onChange} className={selectClass}>
                {SORT_OPTIONS.map((option) => (
                    <option key={option.value} value={option.value}>
                        {option.label}
                    </option>
                ))}
            </select>
        </label>
    );
}

// Shown while the search params are not known yet (inside <Suspense>).
export function SortSelectPlaceholder() {
    return (
        <label className="flex items-center gap-2 text-sm text-slate-600">
            Sort by
            <select disabled className={selectClass}>
                <option>{SORT_OPTIONS[0].label}</option>
            </select>
        </label>
    );
}
