import { SupportQuestion } from "./support-question";

export default function SupportPage() {
    return (
        <div className="space-y-4">
            <p className="text-slate-600">
                Answers come only from our policy documents - with sources. If the policies don&apos;t say,
                the assistant says so.
            </p>
            <SupportQuestion />
        </div>
    );
}
