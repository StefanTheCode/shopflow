using System.ComponentModel;

namespace ProductsApi.Contracts;

// Structured output: MEAI turns this record into a JSON schema and the model must answer in that shape.
// The [Description] attributes end up in the schema - they are part of the prompt.
public record ProductCopy(
    [property: Description("Catchy headline, at most 60 characters")] string Headline,
    [property: Description("Persuasive product description, 2-3 sentences, only facts from the product data")] string Description,
    [property: Description("3-5 lowercase search tags")] IReadOnlyList<string> Tags);

public record ProductSearchResult(ProductDto Product, double Similarity);

public record EmbeddingBackfillResult(int Updated);
