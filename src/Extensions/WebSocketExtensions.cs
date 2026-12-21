using Bromine.Playwright.Extensions.Configuration;
using Microsoft.Playwright;

namespace Bromine.Playwright.Extensions.Extensions;

/// <summary>Wait for <see cref="IWebSocket"/> text frames by content; use the RunAndWaitFor… forms to catch a reply to the action.</summary>
public static class WebSocketExtensions
{
    /// <summary>Wait for a received text frame containing <paramref name="substring"/> and return its text. Playwright 1.66+.</summary>
    public static Task<string> WaitForTextReceivedAsync(this IWebSocket webSocket, string substring, float? timeoutMs = null)
        => webSocket.WaitForTextReceivedAsync(ContainsMatch(substring), timeoutMs);

    /// <summary>Wait for a received text frame whose text satisfies <paramref name="match"/> and return its text. Playwright 1.66+.</summary>
    public static async Task<string> WaitForTextReceivedAsync(this IWebSocket webSocket, Func<string, bool> match, float? timeoutMs = null)
    {
        ArgumentNullException.ThrowIfNull(match);
        var frame = await webSocket.WaitForFrameReceivedAsync(new WebSocketWaitForFrameReceivedOptions
        {
            Predicate = TextMatches(match),
            Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
        });
        return frame.Text!;
    }

    /// <summary>Wait for a sent text frame containing <paramref name="substring"/> and return its text. Playwright 1.66+.</summary>
    public static Task<string> WaitForTextSentAsync(this IWebSocket webSocket, string substring, float? timeoutMs = null)
        => webSocket.WaitForTextSentAsync(ContainsMatch(substring), timeoutMs);

    /// <summary>Wait for a sent text frame whose text satisfies <paramref name="match"/> and return its text. Playwright 1.66+.</summary>
    public static async Task<string> WaitForTextSentAsync(this IWebSocket webSocket, Func<string, bool> match, float? timeoutMs = null)
    {
        ArgumentNullException.ThrowIfNull(match);
        var frame = await webSocket.WaitForFrameSentAsync(new WebSocketWaitForFrameSentOptions
        {
            Predicate = TextMatches(match),
            Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
        });
        return frame.Text!;
    }

    /// <summary>Run <paramref name="action"/> and return the first received text frame containing <paramref name="substring"/>. Playwright 1.66+.</summary>
    public static Task<string> RunAndWaitForTextReceivedAsync(this IWebSocket webSocket, Func<Task> action, string substring, float? timeoutMs = null)
        => webSocket.RunAndWaitForTextReceivedAsync(action, ContainsMatch(substring), timeoutMs);

    /// <summary>Run <paramref name="action"/> and return the first received text frame whose text satisfies <paramref name="match"/>. Playwright 1.66+.</summary>
    public static async Task<string> RunAndWaitForTextReceivedAsync(this IWebSocket webSocket, Func<Task> action, Func<string, bool> match, float? timeoutMs = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(match);
        var frame = await webSocket.RunAndWaitForFrameReceivedAsync(action, new WebSocketRunAndWaitForFrameReceivedOptions
        {
            Predicate = TextMatches(match),
            Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
        });
        return frame.Text!;
    }

    /// <summary>Run <paramref name="action"/> and return the first sent text frame containing <paramref name="substring"/>. Playwright 1.66+.</summary>
    public static Task<string> RunAndWaitForTextSentAsync(this IWebSocket webSocket, Func<Task> action, string substring, float? timeoutMs = null)
        => webSocket.RunAndWaitForTextSentAsync(action, ContainsMatch(substring), timeoutMs);

    /// <summary>Run <paramref name="action"/> and return the first sent text frame whose text satisfies <paramref name="match"/>. Playwright 1.66+.</summary>
    public static async Task<string> RunAndWaitForTextSentAsync(this IWebSocket webSocket, Func<Task> action, Func<string, bool> match, float? timeoutMs = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(match);
        var frame = await webSocket.RunAndWaitForFrameSentAsync(action, new WebSocketRunAndWaitForFrameSentOptions
        {
            Predicate = TextMatches(match),
            Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
        });
        return frame.Text!;
    }

    // Validates eagerly, so a null substring fails before any waiting starts.
    private static Func<string, bool> ContainsMatch(string substring)
    {
        ArgumentNullException.ThrowIfNull(substring);
        return text => text.Contains(substring, StringComparison.Ordinal);
    }

    // Binary frames have no Text, so they never match.
    private static Func<IWebSocketFrame, bool> TextMatches(Func<string, bool> match)
        => frame => frame.Text is { } text && match(text);
}
