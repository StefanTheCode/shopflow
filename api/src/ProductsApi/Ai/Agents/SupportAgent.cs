using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ProductsApi.Contracts;

namespace ProductsApi.Ai.Agents;

// B4: a tool-calling agent (Microsoft Agent Framework) with a human in the loop for anything that changes data.
public sealed class SupportAgent(
    IChatClient chat,
    SupportTools tools,
    SupportConversationStore conversations,
    ILoggerFactory loggerFactory)
{
    private const string Instructions = """
        You are the support agent of ShopFlow, an online store.
        You help customers with product stock, order status and returns.
        Always use the tools to look up stock and orders - never guess numbers, dates or order contents.
        To start a return: call get_order_status first, then create_return_request with the order number,
        the product id and the customer's reason. Ask the customer for anything that is missing.
        Keep answers short and friendly.
        """;

    public async Task<AgentChatResponse> SendAsync(Guid? conversationId, string message, CancellationToken ct)
    {
        var agent = CreateAgent();
        var stored = conversationId is { } id ? await conversations.GetAsync(id, ct) : null;

        var session = stored is null
            ? await agent.CreateSessionAsync(ct)
            : await agent.DeserializeSessionAsync(stored.Session, cancellationToken: ct);

        var response = await agent.RunAsync(message, session, cancellationToken: ct);
        return await SaveAsync(agent, stored is null ? Guid.NewGuid() : conversationId!.Value, session, response, ct);
    }

    // The human decided. Send the decision back into the SAME session: approved -> the tool runs now.
    public async Task<AgentChatResponse?> DecideAsync(Guid conversationId, string requestId, bool approved, CancellationToken ct)
    {
        var stored = await conversations.GetAsync(conversationId, ct);
        var request = stored?.PendingApprovals.OfType<ToolApprovalRequestContent>().FirstOrDefault(r => r.RequestId == requestId);
        if (stored is null || request is null)
        {
            return null;
        }

        var agent = CreateAgent();
        var session = await agent.DeserializeSessionAsync(stored.Session, cancellationToken: ct);
        var decision = new ChatMessage(ChatRole.User, [request.CreateResponse(approved, approved ? null : "Rejected by support staff.")]);

        var response = await agent.RunAsync(decision, session, cancellationToken: ct);
        return await SaveAsync(agent, conversationId, session, response, ct);
    }

    private AIAgent CreateAgent() => chat.AsAIAgent(
        instructions: Instructions,
        name: "shopflow-support",
        tools:
        [
            AIFunctionFactory.Create(tools.GetProductStockAsync, "get_product_stock"),
            AIFunctionFactory.Create(tools.GetOrderStatusAsync, "get_order_status"),
            // Changes data, so a human approves every call: the run stops and returns an approval request.
            new ApprovalRequiredAIFunction(AIFunctionFactory.Create(tools.CreateReturnRequestAsync, "create_return_request")),
        ],
        loggerFactory: loggerFactory);

    private async Task<AgentChatResponse> SaveAsync(
        AIAgent agent, Guid conversationId, AgentSession session, AgentResponse response, CancellationToken ct)
    {
        var approvals = response.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().ToList();

        var sessionJson = await agent.SerializeSessionAsync(session, cancellationToken: ct);
        await conversations.SaveAsync(conversationId, new StoredConversation(sessionJson, approvals), ct);

        return new AgentChatResponse(
            conversationId,
            response.Text,
            [.. approvals.Select(a => a.ToolCall is FunctionCallContent call
                ? new PendingApproval(a.RequestId, call.Name, call.Arguments)
                : new PendingApproval(a.RequestId, "unknown", null))]);
    }
}
