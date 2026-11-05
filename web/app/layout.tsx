import type { Metadata } from "next";
import Link from "next/link";
import "./globals.css";

export const metadata: Metadata = {
    title: "ShopFlow",
    description: "ShopFlow - demo store for the AI for Developers course",
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
    return (
        <html lang="en">
            <body className="min-h-screen bg-slate-50 text-slate-900 antialiased">
                <header className="border-b border-slate-200 bg-white">
                    <nav className="mx-auto flex max-w-6xl items-center gap-8 px-6 py-4">
                        <Link href="/" className="text-xl font-bold tracking-tight">
                            Shop<span className="text-violet-600">Flow</span>
                        </Link>
                        <div className="flex gap-6 text-sm font-medium text-slate-600">
                            <Link href="/" className="hover:text-slate-900">
                                Shop
                            </Link>
                            <Link href="/orders" className="hover:text-slate-900">
                                Orders
                            </Link>
                            <Link href="/support" className="hover:text-slate-900">
                                Support
                            </Link>
                            <Link href="/admin" className="hover:text-slate-900">
                                Admin
                            </Link>
                        </div>
                    </nav>
                </header>
                <main className="mx-auto max-w-6xl px-6 py-10">{children}</main>
            </body>
        </html>
    );
}
