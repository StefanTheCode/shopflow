using Microsoft.Extensions.AI;

namespace ProductsApi.Tests.Fakes;

// A scripted IChatClient: queue the answers the "model" should give, then assert on what it was sent.
// No network, no API key, fully deterministic.
public sealed class FakeChatClient : IChatClient
{
    private readonly Queue<ChatResponse> _responses = new();

    public List<ChatMessage[]> Requests { get; } = [];

    public List<ChatOptions?> RequestOptions { get; } = [];

    public FakeChatClient Reply(string text) => Reply(new ChatResponse(new ChatMessage(ChatRole.Assistant, text)));

    public FakeChatClient Reply(params AIContent[] contents) =>
        Reply(new ChatResponse(new ChatMessage(ChatRole.Assistant, [.. contents])));

    public FakeChatClient Reply(ChatResponse response)
    {
        _responses.Enqueue(response);
        return this;
    }

    public ChatMessage[] LastRequest => Requests[^1];

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        Requests.Add([.. messages]);
        RequestOptions.Add(options);

        return _responses.TryDequeue(out var response)
            ? Task.FromResult(response)
            : throw new InvalidOperationException("FakeChatClient: no response queued for this call.");
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var update in response.ToChatResponseUpdates())
        {
            yield return update;
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose()
    {
    }
}
