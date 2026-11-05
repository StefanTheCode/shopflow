import { SupportQuestion } from "./support-question";

export default function SupportPage() {
    return (
        <div className="max-w-3xl space-y-6">
            <div>
                <h1 className="text-3xl font-bold tracking-tight">Support</h1>
                <p className="text-slate-600">
                    Answers come only from our policy documents - with sources. If the policies don&apos;t
                    say, the assistant says so.
                </p>
            </div>
            <SupportQuestion />
        </div>
    );
}
