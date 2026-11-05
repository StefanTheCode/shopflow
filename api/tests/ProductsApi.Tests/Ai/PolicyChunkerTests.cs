using ProductsApi.Ai.Support;

namespace ProductsApi.Tests.Ai;

public class PolicyChunkerTests
{
    private const string Markdown = """
        # Returns and refunds

        Last updated: October 1, 2026

        ## The 30-day return window

        You can return most items within 30 days.

        ## Opened electronics

        Opened electronics have a 15% restocking fee.
        """;

    [Fact]
    public void Split_CreatesOneChunkPerSection_WithTheHeadingPath()
    {
        var chunks = PolicyChunker.Split("returns.md", Markdown);

        chunks.Select(c => c.Section).Should().Equal(
            "Returns and refunds",
            "Returns and refunds > The 30-day return window",
            "Returns and refunds > Opened electronics");
        chunks.Should().OnlyContain(c => c.Document == "returns.md");
        chunks[2].Content.Should().Be("Opened electronics have a 15% restocking fee.");
    }

    [Fact]
    public void Split_LongSection_IsSplitOnParagraphs()
    {
        var paragraph = new string('a', 700);
        var markdown = $"# Policy\n\n## Long\n\n{paragraph}\n\n{paragraph}\n\n{paragraph}\n";

        var chunks = PolicyChunker.Split("long.md", markdown);

        chunks.Should().HaveCount(3).And.OnlyContain(c => c.Section == "Policy > Long");
        chunks.Should().OnlyContain(c => c.Content.Length <= PolicyChunker.MaxChunkLength);
    }

    [Fact]
    public void Split_SectionWithoutText_ProducesNoChunk()
    {
        var chunks = PolicyChunker.Split("x.md", "# Title\n\n## Empty\n\n## Full\n\nText.\n");

        chunks.Select(c => c.Section).Should().Equal("Title > Full");
    }
}
