import { SupportTabs } from "./support-tabs";

export default function SupportLayout({ children }: { children: React.ReactNode }) {
    return (
        <div className="max-w-3xl space-y-6">
            <h1 className="text-3xl font-bold tracking-tight">Support</h1>
            <SupportTabs />
            {children}
        </div>
    );
}
