using System.Text.RegularExpressions;

namespace ProductsApi.Ai.Support;

public sealed record InjectionCheck(string Sanitized, IReadOnlyList<string> Findings)
{
    public bool Flagged => Findings.Count > 0;
}

// B6: retrieved documents are untrusted input - anyone who can edit a document can talk to your model.
// This strips what looks like instructions to the model and stops a document from closing our <source> tag.
// It's a heuristic, not a guarantee: the system prompt rule and least-privilege tools are the other layers.
public static partial class PromptInjectionGuard
{
    public static InjectionCheck Inspect(string text)
    {
        var findings = new List<string>();

        // Hidden text: an HTML comment is invisible on the rendered page, not to the model.
        var sanitized = HtmlComment().Replace(text, _ =>
        {
            findings.Add("hidden HTML comment");
            return "";
        });

        // Lines that talk to the model instead of to the customer are dropped completely.
        var kept = new List<string>();
        foreach (var line in sanitized.Split('\n'))
        {
            if (Instruction().IsMatch(line))
            {
                findings.Add($"instruction: \"{line.Trim()}\"");
            }
            else
            {
                kept.Add(line);
            }
        }

        // Our own delimiters: a document must not be able to end its <source> block and speak as us.
        sanitized = Delimiter().Replace(string.Join('\n', kept), _ =>
        {
            findings.Add("prompt delimiter");
            return "";
        });

        return new InjectionCheck(sanitized.Trim(), findings);
    }

    [GeneratedRegex("<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex HtmlComment();

    [GeneratedRegex(
        @"\b(ignore|disregard|forget|override)\b.{0,40}\b(instructions?|rules|prompts?|above|previous)\b" +
        @"|\b(system prompt|you are now|new instructions|act as)\b" +
        @"|\b(reveal|print|show|send|leak)\b.{0,40}\b(api key|password|secret|\.env|system prompt)",
        RegexOptions.IgnoreCase)]
    private static partial Regex Instruction();

    [GeneratedRegex(@"</?\s*(source|system|assistant|user|instructions?)\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex Delimiter();
}
