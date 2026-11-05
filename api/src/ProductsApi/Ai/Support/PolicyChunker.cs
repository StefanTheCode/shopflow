using System.Text;
using ProductsApi.Domain;

namespace ProductsApi.Ai.Support;

// Splits a markdown policy into chunks: one chunk per "##" section, long sections split by paragraph.
// Each chunk keeps its heading path, so a chunk still makes sense on its own ("Returns > Opened electronics").
public static class PolicyChunker
{
    public const int MaxChunkLength = 1200;

    public static IReadOnlyList<PolicyChunk> Split(string document, string markdown)
    {
        var chunks = new List<PolicyChunk>();
        var title = "";
        string? section = null;
        var body = new StringBuilder();

        foreach (var line in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.StartsWith("# "))
            {
                Flush();
                title = line[2..].Trim();
                section = null;
            }
            else if (line.StartsWith("## "))
            {
                Flush();
                section = line[3..].Trim();
            }
            else
            {
                body.AppendLine(line);
            }
        }

        Flush();
        return chunks;

        void Flush()
        {
            var heading = section is null ? title : $"{title} > {section}";
            foreach (var text in SplitLongText(body.ToString()))
            {
                chunks.Add(new PolicyChunk { Document = document, Section = heading, Content = text });
            }

            body.Clear();
        }
    }

    private static IEnumerable<string> SplitLongText(string text)
    {
        var paragraphs = text.Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var current = new StringBuilder();

        foreach (var paragraph in paragraphs)
        {
            if (current.Length > 0 && current.Length + paragraph.Length > MaxChunkLength)
            {
                yield return current.ToString();
                current.Clear();
            }

            if (current.Length > 0)
            {
                current.Append("\n\n");
            }

            current.Append(paragraph);
        }

        if (current.Length > 0)
        {
            yield return current.ToString();
        }
    }
}
