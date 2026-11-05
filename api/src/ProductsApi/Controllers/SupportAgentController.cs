using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProductsApi.Ai;
using ProductsApi.Ai.Agents;
using ProductsApi.Contracts;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/support/agent")]
[EnableRateLimiting(AiRateLimits.Policy)]
public class SupportAgentController(SupportAgent agent) : ControllerBase
{
    // Send a chat message. Omit conversationId to start a new conversation.
    [HttpPost]
    public async Task<ActionResult<AgentChatResponse>> Send(AgentChatRequest request, CancellationToken ct)
    {
        return Ok(await agent.SendAsync(request.ConversationId, request.Message, ct));
    }

    // Approve or reject a pending tool call (human in the loop). The agent continues where it stopped.
    // In production only support staff may decide: add [Authorize(Policy = "SupportStaff")] here.
    [HttpPost("approvals")]
    public async Task<ActionResult<AgentChatResponse>> Decide(AgentApprovalDecision decision, CancellationToken ct)
    {
        var response = await agent.DecideAsync(decision.ConversationId, decision.RequestId, decision.Approved, ct);
        return response is null ? NotFound() : Ok(response);
    }
}
