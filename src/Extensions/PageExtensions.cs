using System.Text.Json;
using Microsoft.Playwright;
using Bromine.Playwright.Extensions.Configuration;

namespace Bromine.Playwright.Extensions.Extensions;

/// <summary>
/// Extension methods for <see cref="IPage"/> providing navigation, cookie, 
/// screenshot, and wait helpers.
/// </summary>
public static class PageExtensions
{
    /// <summary>
    /// Navigate to a URL and wait for the network to be idle.
    /// </summary>
    public static async Task NavigateAndWaitAsync(
        this IPage page,
        string url,
        WaitUntilState waitUntil = WaitUntilState.NetworkIdle,
        float? timeoutMs = null)
    {
        await page.GotoAsync(url, new PageGotoOptions
        {
            WaitUntil = waitUntil,
            Timeout = timeoutMs ?? PlaywrightDefaults.NavigationTimeout
        });
    }

    /// <summary>
    /// Navigate to a URL and wait for DOMContentLoaded.
    /// </summary>
    public static async Task NavigateAndWaitForDomAsync(this IPage page, string url, float? timeoutMs = null)
    {
        await page.GotoAsync(url, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = timeoutMs ?? PlaywrightDefaults.NavigationTimeout
        });
    }

    /// <summary>
    /// Reload the page and wait for the specified state.
    /// </summary>
    public static async Task ReloadAndWaitAsync(
        this IPage page,
        WaitUntilState waitUntil = WaitUntilState.NetworkIdle,
        float? timeoutMs = null)
    {
        await page.ReloadAsync(new PageReloadOptions
        {
            WaitUntil = waitUntil,
            Timeout = timeoutMs ?? PlaywrightDefaults.NavigationTimeout
        });
    }

    /// <summary>
    /// Wait for the page URL to contain the specified substring.
    /// </summary>
    public static async Task WaitForUrlContainingAsync(
        this IPage page,
        string urlSubstring,
        float? timeoutMs = null)
    {
        await page.WaitForURLAsync(
            $"**/*{urlSubstring}*",
            new PageWaitForURLOptions
            {
                Timeout = timeoutMs ?? PlaywrightDefaults.NavigationTimeout
            });
    }

    /// <summary>
    /// Wait for a specific network response matching the URL pattern.
    /// </summary>
    public static async Task<IResponse> WaitForResponseAsync(
        this IPage page,
        string urlPattern,
        float? timeoutMs = null)
    {
        return await page.WaitForResponseAsync(
            urlPattern,
            new PageWaitForResponseOptions
            {
                Timeout = timeoutMs ?? PlaywrightDefaults.NavigationTimeout
            });
    }

    /// <summary>
    /// Run <paramref name="action"/> and wait until the dialog it opens (alert, confirm, prompt,
    /// beforeunload) has been closed, returning that dialog. Uses <c>IPage.DialogClosed</c>;
    /// requires Playwright 1.63 or newer.
    /// <para>
    /// Closing is up to your <c>page.Dialog</c> handler (accept or dismiss). With no handler,
    /// Playwright dismisses the dialog automatically, which also counts. The subscription is made
    /// before the action runs, so a dialog that closes immediately is not missed.
    /// </para>
    /// </summary>
    /// <exception cref="TimeoutException">No dialog closed within <paramref name="timeoutMs"/>
    /// (default <see cref="PlaywrightDefaults.ActionTimeout"/>; 0 waits indefinitely).</exception>
    /// <exception cref="PlaywrightException">The page closed or crashed while waiting.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeoutMs"/> is negative.</exception>
    public static async Task<IDialog> WaitForDialogClosedAsync(
        this IPage page,
        Func<Task> action,
        float? timeoutMs = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (timeoutMs < 0)
            throw new ArgumentOutOfRangeException(nameof(timeoutMs), timeoutMs, "Timeout cannot be negative; use 0 for no timeout.");

        var closed = new TaskCompletionSource<IDialog>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnClosed(object? sender, IDialog dialog) => closed.TrySetResult(dialog);
        void OnPageGone(object? sender, IPage p) => closed.TrySetException(
            new PlaywrightException($"The page closed or crashed while waiting for a dialog to close. URL: {p.Url}"));

        page.DialogClosed += OnClosed;
        page.Close += OnPageGone;
        page.Crash += OnPageGone;
        using var timer = new CancellationTokenSource();
        try
        {
            await action().ConfigureAwait(false);

            // 0 means no timeout, as it does for Playwright's own timeouts.
            var ms = timeoutMs ?? PlaywrightDefaults.ActionTimeout;
            var timeout = ms == 0 ? Timeout.InfiniteTimeSpan : TimeSpan.FromMilliseconds(ms);
            var winner = await Task.WhenAny(closed.Task, Task.Delay(timeout, timer.Token)).ConfigureAwait(false);
            if (winner != closed.Task)
                throw new TimeoutException($"No dialog was closed within {ms}ms. URL: {page.Url}");
            return await closed.Task.ConfigureAwait(false);
        }
        finally
        {
            timer.Cancel();
            page.DialogClosed -= OnClosed;
            page.Close -= OnPageGone;
            page.Crash -= OnPageGone;
        }
    }

    /// <summary>
    /// Get a cookie by name from the current browser context.
    /// Returns null if the cookie is not found.
    /// </summary>
    public static async Task<BrowserContextCookiesResult?> GetCookieByNameAsync(
        this IPage page,
        string cookieName)
    {
        var cookies = await page.Context.CookiesAsync();
        return cookies.FirstOrDefault(c =>
            string.Equals(c.Name, cookieName, StringComparison.Ordinal));
    }

    /// <summary>
    /// Set a cookie in the current browser context.
    /// </summary>
    public static async Task SetCookieAsync(
        this IPage page,
        string name,
        string value,
        string? domain = null,
        string path = "/",
        float? expires = null,
        bool? secure = null,
        bool? httpOnly = null,
        SameSiteAttribute? sameSite = null)
    {
        domain ??= new Uri(page.Url).Host;

        await page.Context.AddCookiesAsync(new[]
        {
            new Cookie
            {
                Name = name,
                Value = value,
                Domain = domain,
                Path = path,
                Expires = expires ?? -1,
                Secure = secure,
                HttpOnly = httpOnly,
                SameSite = sameSite
            }
        });
    }

    /// <summary>
    /// Set multiple cookies at once.
    /// </summary>
    public static async Task SetCookiesAsync(this IPage page, params Cookie[] cookies)
    {
        await page.Context.AddCookiesAsync(cookies);
    }

    /// <summary>
    /// Clear all cookies from the browser context.
    /// </summary>
    public static async Task ClearCookiesAsync(this IPage page)
    {
        await page.Context.ClearCookiesAsync();
    }

    /// <summary>
    /// Take a full-page screenshot and return it as a byte array.
    /// </summary>
    public static async Task<byte[]> FullPageScreenshotAsync(this IPage page)
    {
        return await page.ScreenshotAsync(new PageScreenshotOptions { FullPage = true });
    }

    /// <summary>
    /// Take a full-page screenshot in the given format and return it as a byte array.
    /// <see cref="ScreenshotType.Webp"/> requires Playwright 1.62 or newer.
    /// </summary>
    public static async Task<byte[]> FullPageScreenshotAsync(this IPage page, ScreenshotType type)
    {
        return await page.ScreenshotAsync(new PageScreenshotOptions { FullPage = true, Type = type });
    }

    /// <summary>
    /// Take a full-page screenshot and save it to the specified path. The format follows the
    /// extension: <c>.png</c>, <c>.jpg</c>/<c>.jpeg</c>, or <c>.webp</c>.
    /// <para>
    /// Playwright .NET 1.62 rejects a <c>.webp</c> path unless the type is also set, despite the
    /// release notes; this sets it from the extension.
    /// </para>
    /// </summary>
    public static async Task<byte[]> FullPageScreenshotAsync(this IPage page, string savePath)
    {
        return await page.ScreenshotAsync(new PageScreenshotOptions
        {
            FullPage = true,
            Path = savePath,
            Type = string.Equals(Path.GetExtension(savePath), ".webp", StringComparison.OrdinalIgnoreCase)
                ? ScreenshotType.Webp
                : null
        });
    }

    /// <summary>
    /// Take a screenshot and return it as a Base64 string.
    /// </summary>
    public static async Task<string> ScreenshotToBase64Async(this IPage page, bool fullPage = true)
    {
        var bytes = await page.ScreenshotAsync(new PageScreenshotOptions { FullPage = fullPage });
        return Convert.ToBase64String(bytes);
    }

    /// <summary>
    /// Take a screenshot in the given format and return it as a Base64 string, e.g. a compact
    /// <see cref="ScreenshotType.Webp"/> (Playwright 1.62+) for attaching to reports.
    /// </summary>
    public static async Task<string> ScreenshotToBase64Async(this IPage page, ScreenshotType type, bool fullPage = true)
    {
        var bytes = await page.ScreenshotAsync(new PageScreenshotOptions { FullPage = fullPage, Type = type });
        return Convert.ToBase64String(bytes);
    }

    /// <summary>
    /// Try to click a selector. Returns true if clicked, false if element was not found.
    /// Does NOT throw on failure.
    /// </summary>
    public static async Task<bool> TryClickAsync(
        this IPage page,
        string selector,
        float? timeoutMs = null)
    {
        try
        {
            var locator = page.Locator(selector);
            await locator.WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
            });
            await locator.ClickAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Wait for a selector to be visible, then return its text content.
    /// </summary>
    public static async Task<string?> GetVisibleTextAsync(
        this IPage page,
        string selector,
        float? timeoutMs = null)
    {
        var locator = page.Locator(selector);
        await locator.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
        });
        return await locator.TextContentAsync();
    }

    /// <summary>
    /// Evaluate JavaScript expression and return the result as the specified type.
    /// </summary>
    public static async Task<T> EvaluateAsync<T>(this IPage page, string expression)
    {
        return await page.EvaluateAsync<T>(expression);
    }

    /// <summary>
    /// Scroll to the bottom of the page.
    /// </summary>
    public static async Task ScrollToBottomAsync(this IPage page)
    {
        await page.EvaluateAsync("window.scrollTo(0, document.body.scrollHeight)");
    }

    /// <summary>
    /// Scroll to the top of the page.
    /// </summary>
    public static async Task ScrollToTopAsync(this IPage page)
    {
        await page.EvaluateAsync("window.scrollTo(0, 0)");
    }

    /// <summary>
    /// Wait for the page to be in a stable state (no pending network requests).
    /// </summary>
    public static async Task WaitForStableStateAsync(
        this IPage page,
        float? timeoutMs = null)
    {
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle,
            new PageWaitForLoadStateOptions
            {
                Timeout = timeoutMs ?? PlaywrightDefaults.NavigationTimeout
            });
    }

    /// <summary>
    /// Click a locator and wait for a file download. Returns the saved file path.
    /// </summary>
    public static async Task<string> ClickAndDownloadAsync(
        this IPage page,
        string selector,
        string saveDirectory,
        float? timeoutMs = null)
    {
        Directory.CreateDirectory(saveDirectory);

        var download = await page.RunAndWaitForDownloadAsync(
            async () => await page.Locator(selector).ClickAsync(),
            new PageRunAndWaitForDownloadOptions
            {
                Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
            });

        var filename = download.SuggestedFilename;
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var ext = Path.GetExtension(filename);
        var nameWithoutExt = Path.GetFileNameWithoutExtension(filename);
        var uniqueName = $"{nameWithoutExt}_{timestamp}{ext}";
        var savePath = Path.Combine(saveDirectory, uniqueName);

        await download.SaveAsAsync(savePath);
        return savePath;
    }

    /// <summary>
    /// Get the console messages Playwright has recorded for this page, oldest first.
    /// <para>
    /// Unlike the <c>Page.Console</c> event this reads messages retroactively, so there is no
    /// handler to attach before navigating. Playwright currently retains the last 200 messages.
    /// Pass <paramref name="sinceNavigationOnly"/> to drop everything logged before the most
    /// recent navigation. Requires Playwright 1.59 or newer.
    /// </para>
    /// </summary>
    public static async Task<IReadOnlyList<IConsoleMessage>> GetConsoleMessagesAsync(
        this IPage page,
        bool sinceNavigationOnly = false)
    {
        return await page.ConsoleMessagesAsync(new PageConsoleMessagesOptions
        {
            Filter = sinceNavigationOnly
                ? ConsoleMessagesFilter.SinceNavigation
                : ConsoleMessagesFilter.All
        });
    }

    /// <summary>
    /// Get only the <c>error</c>-level console messages recorded for this page.
    /// </summary>
    public static async Task<IReadOnlyList<IConsoleMessage>> GetConsoleErrorsAsync(
        this IPage page,
        bool sinceNavigationOnly = false)
    {
        var messages = await page.GetConsoleMessagesAsync(sinceNavigationOnly);
        return messages
            .Where(m => string.Equals(m.Type, "error", StringComparison.Ordinal))
            .ToList();
    }

    /// <summary>
    /// Discard every console message and page error recorded so far.
    /// <para>
    /// Useful between the arrange and act phases of a test, so a later
    /// <c>Not.HaveConsoleErrorsAsync()</c> only sees what the action itself produced.
    /// </para>
    /// </summary>
    public static async Task ClearConsoleAsync(this IPage page)
    {
        await page.ClearConsoleMessagesAsync();
        await page.ClearPageErrorsAsync();
    }

    /// <summary>
    /// Capture the page's aria snapshot. Equivalent to snapshotting the <c>body</c> locator.
    /// <para>
    /// <paramref name="depth"/> only has an effect in <see cref="AriaSnapshotMode.Ai"/>, whose
    /// output is a nested tree; the default mode returns a flat list that Playwright 1.59 does
    /// not truncate. Use <see cref="GetAriaSnapshotForAiAsync"/> when depth matters.
    /// </para>
    /// </summary>
    public static async Task<string> GetAriaSnapshotAsync(
        this IPage page,
        int? depth = null,
        AriaSnapshotMode? mode = null,
        float? timeoutMs = null)
    {
        return await page.AriaSnapshotAsync(new PageAriaSnapshotOptions
        {
            Depth = depth,
            Mode = mode,
            Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
        });
    }

    /// <summary>
    /// Capture the page's aria snapshot in the AI-optimised shape
    /// (<see cref="AriaSnapshotMode.Ai"/>), for handing page structure to a model.
    /// </summary>
    public static Task<string> GetAriaSnapshotForAiAsync(
        this IPage page,
        int? depth = null,
        float? timeoutMs = null)
        => page.GetAriaSnapshotAsync(depth, AriaSnapshotMode.Ai, timeoutMs);

    /// <summary>Capture the page's aria snapshot as parsed JSON; <paramref name="depth"/> only applies in <see cref="AriaSnapshotMode.Ai"/>. Playwright 1.66+.</summary>
    public static async Task<JsonElement> GetAriaSnapshotJsonAsync(
        this IPage page,
        int? depth = null,
        AriaSnapshotMode? mode = null,
        bool? boxes = null,
        float? timeoutMs = null)
    {
        var json = await page.AriaSnapshotJSONAsync(new PageAriaSnapshotJSONOptions
        {
            Depth = depth,
            Mode = mode,
            Boxes = boxes,
            Timeout = timeoutMs ?? PlaywrightDefaults.ActionTimeout
        });
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    /// <summary>
    /// Start recording a screencast to <paramref name="savePath"/>, creating the directory if
    /// it does not exist. The video is written when the screencast stops.
    /// <para>
    /// Either <c>await using</c> the returned handle or call <see cref="StopScreencastAsync"/>.
    /// Requires Playwright 1.59 or newer.
    /// </para>
    /// </summary>
    public static async Task<IAsyncDisposable> StartScreencastAsync(
        this IPage page,
        string savePath,
        int? quality = null)
    {
        var directory = Path.GetDirectoryName(savePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        return await page.Screencast.StartAsync(new ScreencastStartOptions
        {
            Path = savePath,
            Quality = quality
        });
    }

    /// <summary>
    /// Start recording a screencast to <paramref name="savePath"/> with full control over the
    /// remaining <see cref="ScreencastStartOptions"/> — video size (Playwright 1.61+), quality,
    /// or an <c>OnFrame</c> callback — without a parameter per option.
    /// <para>
    /// The options are copied, never mutated, and <paramref name="savePath"/> always wins over
    /// <see cref="ScreencastStartOptions.Path"/>, so the file written is the one this call names.
    /// </para>
    /// </summary>
    public static async Task<IAsyncDisposable> StartScreencastAsync(
        this IPage page,
        string savePath,
        ScreencastStartOptions options)
    {
        var directory = Path.GetDirectoryName(savePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        return await page.Screencast.StartAsync(new ScreencastStartOptions(options) { Path = savePath });
    }

    /// <summary>
    /// Stop the screencast and write the video to the path it was started with.
    /// </summary>
    public static Task StopScreencastAsync(this IPage page) => page.Screencast.StopAsync();

    /// <summary>
    /// Record a screencast of <paramref name="action"/> and return the saved video path.
    /// The screencast is stopped even if the action throws.
    /// </summary>
    public static async Task<string> RecordScreencastAsync(
        this IPage page,
        string savePath,
        Func<Task> action,
        int? quality = null)
    {
        _ = await page.StartScreencastAsync(savePath, quality);
        try
        {
            await action();
        }
        finally
        {
            await page.StopScreencastAsync();
        }

        return savePath;
    }

    /// <summary>
    /// Record a screencast of <paramref name="action"/> with full control over the remaining
    /// <see cref="ScreencastStartOptions"/>, and return the saved video path. The options are
    /// handled as <see cref="StartScreencastAsync(IPage, string, ScreencastStartOptions)"/>
    /// describes; the screencast is stopped even if the action throws.
    /// </summary>
    public static async Task<string> RecordScreencastAsync(
        this IPage page,
        string savePath,
        ScreencastStartOptions options,
        Func<Task> action)
    {
        _ = await page.StartScreencastAsync(savePath, options);
        try
        {
            await action();
        }
        finally
        {
            await page.StopScreencastAsync();
        }

        return savePath;
    }

    /// <summary>
    /// Annotate the running screencast with the action Playwright is performing, so the recorded
    /// video shows what each step was doing.
    /// <para>
    /// Turn the annotations back off with <see cref="HideScreencastActionsAsync"/>.
    /// </para>
    /// </summary>
    public static async Task ShowScreencastActionsAsync(
        this IPage page,
        AnnotatePosition? position = null,
        float? durationMs = null,
        int? fontSize = null)
    {
        // Playwright 1.59 returns a no-op disposable here, so scoping it with `await using`
        // would silently do nothing — HideScreencastActionsAsync is the real off switch.
        // FontSize is deprecated since Playwright 1.64; Style.Title is its documented replacement.
        _ = await page.Screencast.ShowActionsAsync(new ScreencastShowActionsOptions
        {
            Position = position,
            Duration = durationMs,
            Style = fontSize is null ? null : new ScreencastActionStyle { Title = $"font-size: {fontSize.Value}px" }
        });
    }

    /// <summary>
    /// Annotate the running screencast with custom CSS for the action decorations: the title text,
    /// the box over the target element, and the marker at the action point. Each is a CSS
    /// declaration list such as <c>"font-size: 32px; background: #333"</c>. The title is always
    /// shown (its style only adds CSS); the highlight box and point marker are shown only when
    /// their style is set. Requires Playwright 1.64 or newer.
    /// <para>
    /// Turn the annotations back off with <see cref="HideScreencastActionsAsync"/>.
    /// </para>
    /// </summary>
    public static async Task ShowScreencastActionsAsync(
        this IPage page,
        ScreencastActionStyle style,
        AnnotatePosition? position = null,
        float? durationMs = null)
    {
        ArgumentNullException.ThrowIfNull(style);

        _ = await page.Screencast.ShowActionsAsync(new ScreencastShowActionsOptions
        {
            Position = position,
            Duration = durationMs,
            Style = style
        });
    }

    /// <summary>
    /// Annotate the running screencast with full control over
    /// <see cref="ScreencastShowActionsOptions"/> — including the pointer <c>Cursor</c> marker
    /// Playwright 1.61 added — without a parameter per option.
    /// <para>
    /// Returns a plain <see cref="Task"/> rather than the raw API's <see cref="IAsyncDisposable"/>,
    /// which is a no-op stub whose <c>await using</c> would silently do nothing —
    /// <see cref="HideScreencastActionsAsync"/> is the real off switch.
    /// </para>
    /// </summary>
    public static async Task ShowScreencastActionsAsync(this IPage page, ScreencastShowActionsOptions options)
        => _ = await page.Screencast.ShowActionsAsync(options);

    /// <summary>
    /// Stop annotating the running screencast with actions.
    /// </summary>
    public static Task HideScreencastActionsAsync(this IPage page)
        => page.Screencast.HideActionsAsync();
}

