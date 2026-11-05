using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace ProductsApi.Tests.Fakes;

// A deterministic stand-in for text-embedding-3-small: a hashed bag of words.
// Texts that share words get similar vectors, so ranking is predictable - but it does NOT understand meaning
// (no synonyms). It tests the plumbing and the SQL, not the model.
public sealed partial class FakeEmbeddingGenerator(int dimensions = 1536) : IEmbeddingGenerator<string, Embedding<float>>
{
    private static readonly HashSet<string> StopWords =
        ["the", "and", "for", "with", "you", "your", "can", "are", "what", "how", "does", "our", "from", "that", "this", "after"];

    public int Calls { get; private set; }

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(values.Select(v => new Embedding<float>(Embed(v)))));
    }

    public float[] Embed(string text)
    {
        var vector = new float[dimensions];
        foreach (Match word in Word().Matches(text.ToLowerInvariant()))
        {
            if (word.Length < 3 || StopWords.Contains(word.Value))
            {
                continue;
            }

            var stem = word.Value.Length > 4 ? word.Value[..4] : word.Value; // "returns" ~ "return", "shoes" ~ "shoe"
            var bucket = BitConverter.ToUInt32(SHA256.HashData(Encoding.UTF8.GetBytes(stem))) % (uint)dimensions;
            vector[bucket] += 1f;
        }

        var length = MathF.Sqrt(vector.Sum(x => x * x));
        return length == 0 ? vector : [.. vector.Select(x => x / length)];
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose()
    {
    }

    [GeneratedRegex("[a-z0-9]+")]
    private static partial Regex Word();
}
