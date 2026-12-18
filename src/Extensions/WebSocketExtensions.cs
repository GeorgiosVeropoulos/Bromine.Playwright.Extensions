using Bromine.Playwright.Extensions.Configuration;
using Microsoft.Playwright;

namespace Bromine.Playwright.Extensions.Extensions;

/// <summary>Wait for <see cref="IWebSocket"/> text frames by content; use the RunAndWaitFor… forms to catch a reply to the action.</summary>
public static class WebSocketExtensions
{
    /// <summary>Wait for a received text frame containing <paramref name="substring"/> and return its text. Playwright 1.66+.</summary>
    public static async Task<string> WaitForTextReceivedAsync(this IWebSocket webSocket, string substring, float? timeoutMs = null)
    {
        ArgumentNullException.ThrowIfNull(substring);
        var frame = await webSocket.WaitForFrameReceivedAsync(new WebSocketWaitForFrameReceivedOptions
        {
            Predicate = f => Contains(f, substring),
            Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
        });
        return frame.Text!;
    }

    /// <summary>Wait for a sent text frame containing <paramref name="substring"/> and return its text. Playwright 1.66+.</summary>
    public static async Task<string> WaitForTextSentAsync(this IWebSocket webSocket, string substring, float? timeoutMs = null)
    {
        ArgumentNullException.ThrowIfNull(substring);
        var frame = await webSocket.WaitForFrameSentAsync(new WebSocketWaitForFrameSentOptions
        {
            Predicate = f => Contains(f, substring),
            Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
        });
        return frame.Text!;
    }

    /// <summary>Run <paramref name="action"/> and return the first received text frame containing <paramref name="substring"/>. Playwright 1.66+.</summary>
    public static async Task<string> RunAndWaitForTextReceivedAsync(this IWebSocket webSocket, Func<Task> action, string substring, float? timeoutMs = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(substring);
        var frame = await webSocket.RunAndWaitForFrameReceivedAsync(action, new WebSocketRunAndWaitForFrameReceivedOptions
        {
            Predicate = f => Contains(f, substring),
            Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
        });
        return frame.Text!;
    }

    /// <summary>Run <paramref name="action"/> and return the first sent text frame containing <paramref name="substring"/>. Playwright 1.66+.</summary>
    public static async Task<string> RunAndWaitForTextSentAsync(this IWebSocket webSocket, Func<Task> action, string substring, float? timeoutMs = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(substring);
        var frame = await webSocket.RunAndWaitForFrameSentAsync(action, new WebSocketRunAndWaitForFrameSentOptions
        {
            Predicate = f => Contains(f, substring),
            Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
        });
        return frame.Text!;
    }

    // Binary frames have no Text, so they never match.
    private static bool Contains(IWebSocketFrame frame, string substring)
        => frame.Text?.Contains(substring, StringComparison.Ordinal) == true;
}
