using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Contracts;

// Structured output: MEAI turns this record into a JSON schema and the model must answer in that shape.
// The [Description] attributes end up in the schema - they are part of the prompt.
public record ProductCopy(
    [property: Description("Catchy headline, at most 60 characters")] string Headline,
    [property: Description("Persuasive product description, 2-3 sentences, only facts from the product data")] string Description,
    [property: Description("3-5 lowercase search tags")] IReadOnlyList<string> Tags);

public record ProductSearchResult(ProductDto Product, double Similarity);

public record EmbeddingBackfillResult(int Updated);

public record PolicyIngestResult(int Documents, int Chunks);

public record AskRequest([Required, StringLength(500, MinimumLength = 3)] string Question);

public record SupportAnswer(string Answer, IReadOnlyList<SupportSource> Sources);

public record SupportSource(int Number, string Document, string Section, string Excerpt);

public record AgentChatRequest(Guid? ConversationId, [Required, StringLength(1000)] string Message);

public record AgentApprovalDecision(Guid ConversationId, [Required] string RequestId, bool Approved);

public record AgentChatResponse(Guid ConversationId, string Reply, IReadOnlyList<PendingApproval> Approvals);

public record PendingApproval(string RequestId, string Tool, IDictionary<string, object?>? Arguments);
