using Halloagen.Core;
using System.Runtime.CompilerServices;
using System.Text;

namespace Halloagen.Providers;

public readonly record struct SseEvent(string? Name, string Data);

/// <summary>
/// Minimal server-sent-events reader (https://developer.mozilla.org/docs/Web/API/Server-sent_events/Event_source_format):
/// splits events on blank lines, supports multiple data: lines, event: names, CRLF endings and comment keep-alives.
/// </summary>
public static class SseParser
{
    public static async IAsyncEnumerable<SseEvent> ReadEventsAsync(
        TextReader reader,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var data = new StringBuilder();
        string? eventName = null;

        while (true)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line is null) break;
            line = line.TrimEnd('\r');

            if (line.Length == 0)
            {
                if (data.Length > 0) yield return new SseEvent(eventName, data.ToString());
                data.Clear();
                eventName = null;
                continue;
            }

            if (line[0] == ':') continue; // comment / keep-alive

            if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                if (data.Length > 0) data.Append('\n');
                data.Append(line[5..].TrimStart());
            }
            else if (line.StartsWith("event:", StringComparison.Ordinal))
            {
                eventName = line[6..].TrimStart();
            }
            // id: / retry: fields are ignored on purpose.
        }

        if (data.Length > 0) yield return new SseEvent(eventName, data.ToString());
    }
}
