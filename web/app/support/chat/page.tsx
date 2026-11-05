import { AgentChat } from "./agent-chat";

export default function SupportChatPage() {
    return (
        <div className="space-y-4">
            <p className="text-slate-600">
                The support agent looks up stock and orders with tools. Anything that changes data - like a
                return request - waits for a human to approve it.
            </p>
            <AgentChat />
        </div>
    );
}
