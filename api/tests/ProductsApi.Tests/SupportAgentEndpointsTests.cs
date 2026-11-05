using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using ProductsApi.Contracts;
using ProductsApi.Data;
using ProductsApi.Domain;

namespace ProductsApi.Tests;

// The whole agent loop without an API key: the fake "model" asks for tool calls, the Agent Framework runs them
// (or stops for approval), and we check what reached the database.
public class SupportAgentEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task StockQuestion_AgentCallsTheToolAndAnswers()
    {
        factory.ChatClient
            .Reply(Call("call_1", "get_product_stock", new() { ["productId"] = 4 }))
            .Reply("We have 3 USB-C Docks in stock.");

        var turn = await Send(new AgentChatRequest(null, "Do you have the USB-C dock in stock?"));

        turn.Reply.Should().Be("We have 3 USB-C Docks in stock.");
        turn.Approvals.Should().BeEmpty();
        var toolResult = factory.ChatClient.LastRequest.SelectMany(m => m.Contents).OfType<FunctionResultContent>().Single();
        toolResult.Result!.ToString().Should().Contain("3 in stock");
        factory.ChatClient.RequestOptions[^1]!.Tools!.Select(t => t.Name)
            .Should().BeEquivalentTo("get_product_stock", "get_order_status", "create_return_request");
    }

    [Fact]
    public async Task ReturnRequest_StopsForApproval_AndRunsOnlyAfterApproval()
    {
        var orderId = await CreateOrder(productId: 1);
        factory.ChatClient.Reply(Call("call_2", "create_return_request", new() { ["orderId"] = orderId, ["productId"] = 1, ["reason"] = "Too loud" }));

        var first = await Send(new AgentChatRequest(null, $"I want to return the keyboard from order {orderId}, it's too loud."));

        var approval = first.Approvals.Should().ContainSingle().Subject;
        approval.Tool.Should().Be("create_return_request");
        approval.Arguments!["orderId"]!.ToString().Should().Be(orderId.ToString());
        (await ReturnRequestsFor(orderId)).Should().BeEmpty("nothing runs before a human approves");

        factory.ChatClient.Reply("Done! Your return request is created.");
        var second = await Decide(new AgentApprovalDecision(first.ConversationId, approval.RequestId, Approved: true));

        second.Reply.Should().Be("Done! Your return request is created.");
        second.Approvals.Should().BeEmpty();
        (await ReturnRequestsFor(orderId)).Should().ContainSingle().Which.Reason.Should().Be("Too loud");
    }

    [Fact]
    public async Task ReturnRequest_Rejected_NeverRuns_AndTheModelIsTold()
    {
        var orderId = await CreateOrder(productId: 3);
        factory.ChatClient.Reply(Call("call_3", "create_return_request", new() { ["orderId"] = orderId, ["productId"] = 3, ["reason"] = "Changed my mind" }));
        var first = await Send(new AgentChatRequest(null, $"Return the headphones from order {orderId}"));

        factory.ChatClient.Reply("OK, I did not create the return.");
        var second = await Decide(new AgentApprovalDecision(first.ConversationId, first.Approvals[0].RequestId, Approved: false));

        second.Reply.Should().Be("OK, I did not create the return.");
        (await ReturnRequestsFor(orderId)).Should().BeEmpty();
        factory.ChatClient.LastRequest.SelectMany(m => m.Contents).OfType<FunctionResultContent>().Last()
            .Result!.ToString().Should().Contain("rejected");
    }

    [Fact]
    public async Task Decide_UnknownRequest_Returns404()
    {
        var response = await _client.PostAsJsonAsync("/api/support/agent/approvals",
            new AgentApprovalDecision(Guid.NewGuid(), "nope", true), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static FunctionCallContent Call(string id, string name, Dictionary<string, object?> arguments) => new(id, name, arguments);

    private async Task<AgentChatResponse> Send(AgentChatRequest request)
    {
        var response = await _client.PostAsJsonAsync("/api/support/agent", request, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AgentChatResponse>(TestContext.Current.CancellationToken))!;
    }

    private async Task<AgentChatResponse> Decide(AgentApprovalDecision decision)
    {
        var response = await _client.PostAsJsonAsync("/api/support/agent/approvals", decision, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AgentChatResponse>(TestContext.Current.CancellationToken))!;
    }

    // A fresh order is always inside the 30-day return window, whatever today's date is.
    private async Task<int> CreateOrder(int productId)
    {
        var response = await _client.PostAsJsonAsync("/api/orders",
            new CreateOrderRequest("ana@example.com", CustomerTier.Regular, null, [new CreateOrderLine(productId, 1)]),
            TestContext.Current.CancellationToken);
        return (await response.Content.ReadFromJsonAsync<OrderDto>(TestContext.Current.CancellationToken))!.Id;
    }

    private async Task<List<ReturnRequest>> ReturnRequestsFor(int orderId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().ReturnRequests
            .Where(r => r.OrderId == orderId)
            .ToListAsync(TestContext.Current.CancellationToken);
    }
}
