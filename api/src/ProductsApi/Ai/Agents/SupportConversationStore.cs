using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Caching.Distributed;

namespace ProductsApi.Ai.Agents;

// What we need to continue a conversation in the next HTTP request:
// the agent session (chat history + framework state) and the approval requests waiting for a human.
public sealed record StoredConversation(JsonElement Session, IReadOnlyList<AIContent> PendingApprovals);

// HTTP is stateless, the agent isn't. IDistributedCache = memory in dev, Redis in production.
public sealed class SupportConversationStore(IDistributedCache cache)
{
    private static readonly DistributedCacheEntryOptions Expiry = new() { SlidingExpiration = TimeSpan.FromHours(1) };

    public async Task<StoredConversation?> GetAsync(Guid conversationId, CancellationToken ct)
    {
        var json = await cache.GetAsync(Key(conversationId), ct);
        return json is null ? null : JsonSerializer.Deserialize<StoredConversation>(json, AIJsonUtilities.DefaultOptions);
    }

    public Task SaveAsync(Guid conversationId, StoredConversation conversation, CancellationToken ct) =>
        cache.SetAsync(Key(conversationId), JsonSerializer.SerializeToUtf8Bytes(conversation, AIJsonUtilities.DefaultOptions), Expiry, ct);

    private static string Key(Guid conversationId) => $"support-agent:{conversationId}";
}
