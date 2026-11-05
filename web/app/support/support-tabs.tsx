"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

const tabs = [
    { href: "/support", label: "Policy answers" },
    { href: "/support/chat", label: "Support agent" },
];

export function SupportTabs() {
    const pathname = usePathname();

    return (
        <nav className="flex gap-2 border-b border-slate-200">
            {tabs.map((tab) => (
                <Link
                    key={tab.href}
                    href={tab.href}
                    className={
                        pathname === tab.href
                            ? "-mb-px border-b-2 border-violet-600 px-3 py-2 text-sm font-semibold text-violet-700"
                            : "px-3 py-2 text-sm text-slate-600 hover:text-slate-900"
                    }
                >
                    {tab.label}
                </Link>
            ))}
        </nav>
    );
}
