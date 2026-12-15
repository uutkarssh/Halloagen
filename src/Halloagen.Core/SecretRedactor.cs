using System.Text.RegularExpressions;
using System.Linq;

namespace Halloagen.Core;

/// <summary>
/// Redacts anything that looks like an API key or token before it reaches logs or crash reports.
/// Deliberately over-matches: a false positive costs a log line of asterisks, a miss could cost a key.
/// </summary>
public static class SecretRedactor
{
    private static readonly Regex[] Patterns =
    {
        new(@"(?:sk|rk)-[A-Za-z0-9_-]{6,}", RegexOptions.Compiled),                      // OpenAI-style keys
        new(@"gh[pousr]_[A-Za-z0-9]{20,}", RegexOptions.Compiled),                       // GitHub tokens
        new(@"AIza[0-9A-Za-z_-]{20,}", RegexOptions.Compiled),                          // Google API keys
        new(@"sk-ant-[A-Za-z0-9_-]{8,}", RegexOptions.Compiled),                         // Anthropic keys
        new(@"(?i)bearer\s+[A-Za-z0-9._~+/-]{15,}", RegexOptions.Compiled),               // Bearer headers
        new(@"(?i)(api[-_]?key|apikey|token|secret)""?\s*[:=]\s*""?[A-Za-z0-9._-]{12,}", RegexOptions.Compiled), // key=value pairs
    };

    public static string Redact(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        foreach (var pattern in Patterns)
        {
            text = pattern.Replace(text, m =>
                m.Value.Length <= 8 ? new string('*', m.Value.Length)
                                    : m.Value[..4] + new string('*', Math.Min(12, m.Value.Length - 8)) + m.Value[^4..]);
        }
        return text;
    }
}
