# Changelog

What changed in each release of Bromine.Playwright.Extensions. The package minor version tracks the
Playwright minor version (Playwright 1.59 → 1.3.0, 1.66 → 1.10.0). Each entry lists the new APIs,
the caveats found while testing that Playwright release, its breaking changes, and what was
intentionally not wrapped.

## [1.10.1] — 2026-12-21

Still requires **Microsoft.Playwright 1.66.1+**. Additive only.

```csharp
using Bromine.Playwright.Extensions.Extensions;

// Retry until the response passes, then keep it: the passing response is returned undisposed,
// and every failed attempt's response is disposed.
var response = await request
    .Send(r => r.GetAsync("/api/orders/42"))
    .Until(res => res.Should().BeOKAsync().BodyContainsAsync("\"status\":\"shipped\""))
    .Within(TimeSpan.FromSeconds(60))
    .Every(TimeSpan.FromMilliseconds(500));
var order = await response.JsonAsync();

// WebSocket waits take a match function as well as a substring
string ready = await ws.RunAndWaitForTextReceivedAsync(
    () => page.ClickAsync("#connect"),
    text => text.Contains("ready", StringComparison.OrdinalIgnoreCase));
string id = await ws.WaitForTextSentAsync(new Regex(@"^order-\d+$").IsMatch);
```

- `request.Send(…).Until(…)` sends nothing until awaited, and awaiting it twice returns the same
  response without re-sending. `Within` and `Every` are optional: the defaults are
  `PlaywrightDefaults.ToPassTimeout` and Playwright's 100, 250, 500, 1000 ms intervals.
  `Until` also takes an async assertion (`async res => { … }`).
- The unawaited-chain analyzer covers the builder: an unawaited `request.Send(…)` chain is error
  BROE001, and storing one in a variable is warning BROW201.
- An exception thrown by a WebSocket match function ends the wait at once with that exception,
  rather than running to the timeout. Binary frames are never passed to the match function.
- A literal `null` passed as the WebSocket search argument is now ambiguous between the substring
  and match-function overloads. Such calls always threw `ArgumentNullException` anyway; cast to
  `(string)` or `(Func<string, bool>)` if you need one.

## [1.10.0] — 2026-12-18

Requires **Microsoft.Playwright 1.66.1+**. Playwright 1.66: retry blocks, plus helpers for APIs the
release notes don't mention.

```csharp
using Bromine.Playwright.Extensions.Assertions;
using Bromine.Playwright.Extensions.Configuration;
using Bromine.Playwright.Extensions.Extensions;

// Retry blocks — wrap Expect(callback).ToPassAsync(); use the existing .Should() chains inside.
// An IAPIResponse never changes, so the request is re-sent on every attempt.
await request.Should().EventuallyRespondAsync(
    r => r.GetAsync("/api/status"),
    res => res.Should().BeOKAsync().BodyContainsAsync("ready"),
    timeout: TimeSpan.FromSeconds(60));

await request.Should().AllPassAsync(async r =>
{
    var users = await r.GetAsync("/api/users");
    await users.Should().BeOKAsync().BodyContainsAsync("Alice");
}, intervals: [TimeSpan.FromMilliseconds(500)]);

await page.Should().AllPassAsync(async p =>
{
    await p.Locator("#refresh").ClickAsync();
    await p.Locator(".row").Should().HaveCountAsync(3);
});
await page.Locator("#status").Should().AllPassAsync(async l => { /* … */ });

PlaywrightDefaults.ToPassTimeout = 60_000;   // default 30s → SetDefaultExpectToPassTimeout

// Page errors since the last navigation (PageErrorsAsync filter)
await page.Should().Not.HavePageErrorsAsync(sinceNavigationOnly: true);

// Context and page
var watcher = await context.NewBackgroundPageAsync();           // NewPageAsync(Background = true)
await context.UseHttpCredentialsAsync("bob", "pw");             // SetHTTPCredentialsAsync, mid-test
await context.StartHarRecordingWithResourcesAsync("net.har", "net-bodies");

// Aria snapshot as JSON
JsonElement nodes = await page.GetAriaSnapshotJsonAsync(boxes: true);
JsonElement form = await page.Locator("form").GetAriaSnapshotJsonAsync();

// WebSocket text frames
string reply = await ws.RunAndWaitForTextReceivedAsync(() => page.ClickAsync("#send"), "ack");
string sent = await ws.WaitForTextSentAsync("subscribe");
```

Retry semantics: `AllPassAsync` / `EventuallyRespondAsync` re-run the whole block until it completes
without throwing, waiting `intervals` between attempts (Playwright's default: 100, 250, 500, 1000 ms,
then 1000 ms). The block timeout defaults to `PlaywrightDefaults.ToPassTimeout` (30 s), separate from
`AssertionTimeout`. Each inner assertion still waits up to `AssertionTimeout` per attempt, so pass a
short timeout to inner assertions when the block's own action is what needs repeating. The failure
is the last attempt's exception, with `because` prepended. Retry blocks cannot be negated (`Not`
throws `NotSupportedException`); negate the assertions inside the block. `EventuallyRespondAsync`
disposes each attempt's response.

### Caveats found while testing 1.66

Verified against Microsoft.Playwright 1.66.1 on Chromium, Firefox and WebKit, in Debug and Release,
and headed on Chromium:

| API | Status |
|---|---|
| Assertion failure messages | Not in the release notes. The text changed from `Locator expected to be visible` to `Expect(locator).ToBeVisibleAsync() failed` (and similarly for every matcher). Tests matching on message text need updating; the exception type is unchanged. |
| `ILocator`/`IPage.AriaSnapshotJSONAsync` | Not in the release notes. Works; `Depth` is ignored except in `AriaSnapshotMode.Ai`, as for the text snapshot. |
| `IWebSocket.WaitForFrameReceived/SentAsync`, `RunAndWaitFor…` | Not in the release notes. Work. A plain wait misses a frame that arrived before it started; use the `RunAndWaitFor…` forms. |
| `IBrowserContext.SetHTTPCredentialsAsync` | Not in the release notes. Works, including per-origin lists. |
| `PageErrorsAsync(PagePageErrorsOptions { Filter })` | Not in the release notes. Works. |
| `TracingStartHarOptions.ResourcesDir` | Not in the release notes. Works. |
| `BrowserContextNewPageOptions.Background` | Headless, every page reports `visible` and focused, so the option has no observable effect there. |
| `Expect(callback).ToPassAsync()` | Throws `PlaywrightAssertionException` with the last attempt's exception as `InnerException`. |

### Breaking changes in Playwright 1.66

- Assertion failure messages changed format (see above).
- Event handlers, route handlers, bindings and wait predicates run on a dedicated thread per
  connection, without the caller's `ExecutionContext`. Don't block on Playwright calls inside them
  (`.Result`, `.Wait()`), and capture `AsyncLocal` / NUnit `TestContext` before registering. This
  library's own handlers don't block or use either.
- `IPlaywrightAssertions` was removed; use the static `Assertions.Expect`. Not used by this library.
- `Locator.WaitForFunctionAsync` awaits a promise returned by the predicate.
- Aria snapshots add `[required]` to required controls, and `<option>`/`<optgroup>` names use their
  `label` attribute; `MatchAriaSnapshotAsync` expectations may need updating. AI-mode snapshots
  shorten link URLs relative to the document base URI.
- Cookies added with `Url` get the RFC 6265 default path (`/api/login` → `/api`), which affects the
  `SetCookieAsync` helpers that take a URL. Pass `Path` explicitly for a specific scope.

### Intentionally not wrapped from 1.66

- `ConnectOverCDPAsync("extension://…")` / `remote-debugging://` URLs — need a human to pick tabs
  in the Playwright Extension, or an already-running user browser
- `BrowserTypeConnectOptions.LaunchOptions` (`ConnectLaunchOptions`) — only applies to a remote
  launch server; this library's builder launches browsers locally
- `ICDPSession.AnyEvent` — CDP sessions are outside this library's scope
- MP4 screencasts — no new API: pass a `.mp4` path to the existing `StartScreencastAsync` /
  `RecordScreencastAsync` (Chromium only)
- Test-runner base class changes (`PLAYWRIGHT_BROWSER`, `MaxBrowsersPerWorker`) — apply to
  `Microsoft.Playwright.NUnit`/`MSTest`/`xUnit`, which this library doesn't depend on

## [1.9.0] — 2026-12-11

Requires **Microsoft.Playwright 1.65.2+**. Playwright 1.65: assertion exception type.

Playwright 1.65 throws `PlaywrightAssertionException` (a subclass of `PlaywrightException`) when an
`Expect` assertion fails, and plain `PlaywrightException` for other failures. Every assertion in
this library now follows the same rule:

| Failure | Exception |
|---|---|
| Assertion not met: wrapped Playwright assertions **and** this library's own (count comparisons, `SatisfyAsync`, storage, console/page-error, WebMCP, response and API-response assertions) | `PlaywrightAssertionException` |
| Usage or runtime error in this library's own assertions (a `SatisfyAsync` predicate that throws or returns a Promise, or matches several elements; WebMCP not enabled; a closed page; response timing unavailable) | `PlaywrightException` |

Wrapped assertions report whatever Playwright reports. Inside `Expect`, Playwright treats even a
strict-mode violation as a failed assertion (`PlaywrightAssertionException`).

A `because` message is prepended to the failure without changing its type; the original exception
is the `InnerException`.

```csharp
try
{
    await page.Locator("#save").Should().BeEnabledAsync(because: "the form is complete");
}
catch (PlaywrightAssertionException ex)   // "the form is complete\nLocator expected to be enabled…"
{
}
```

`catch (PlaywrightException)` still catches both. Exact-type checks need updating, e.g. NUnit's
`Assert.ThrowsAsync<PlaywrightException>` on an assertion failure becomes
`Assert.ThrowsAsync<PlaywrightAssertionException>` (or use `Assert.CatchAsync<PlaywrightException>`).

### Caveats found while testing 1.65

Verified against Microsoft.Playwright 1.65.2 on Chromium, Firefox and WebKit:

| API | Status |
|---|---|
| `PlaywrightAssertionException` | Not in the release notes. Thrown by every failing `Expect` assertion; derives from `PlaywrightException`. |
| `ILocator.NormalizeAsync` | The release notes' "converts a locator to C# code" is what `NormalizedSelectorAsync` returns, e.g. `GetByTestId("save")`, or the `Describe()` text if one was set. |
| `CDPSessionSendOptions.Timeout` | New option on `ICDPSession.SendAsync`; not used by this library. |

### Breaking changes in Playwright 1.65

- `ICDPSession.SendAsync(method, params)` was replaced by `SendAsync(method, params, options = null)`.
  Source-compatible, but binary-breaking for code compiled against ≤ 1.64. This library doesn't
  call it.
- Actions (`ClickAsync`, `CheckAsync`, `TapAsync`, `FillAsync`, `ClearAsync`, `SelectOptionAsync`)
  wait for the element to be not inert, and time out if it stays inert. That includes `TryClickAsync`.
- Cookie matching follows RFC 6265: host-only cookies no longer match subdomains, and `Path=/api`
  no longer matches `/apiv2`. `SetCookieAsync` helpers that take a URL create host-only cookies.
- Proxy `username`/`password` (`WithProxy`) answer only the proxy's challenge and are no longer
  sent to websites (per the release notes; the API docs are unchanged, and this wasn't tested here). Use `WithHttpCredentials` / `WithHttpCredentialsFor` for site logins.
- Text the browser doesn't render is excluded from accessible names and aria snapshots, which
  affects `GetByRole` with a name and the aria snapshot assertions.
- `ParamsString` on API requests is appended to the URL's existing query instead of replacing it.

### Intentionally not wrapped from 1.65

- `CDPSessionSendOptions.Timeout` — CDP sessions are outside this library's scope

## [1.8.0] — 2026-12-11

Requires **Microsoft.Playwright 1.64.1+**. Playwright 1.64 APIs.

```csharp
using Bromine.Playwright.Extensions.Assertions;
using Bromine.Playwright.Extensions.Builders;
using Bromine.Playwright.Extensions.Extensions;

// WebMCP (experimental): enable it at launch, then assert on the tools a page registers
await using var result = await PlaywrightBrowserBuilder.Create().WithChromium().WithWebMcp().BuildAsync();
var page = await result.Browser.NewPageAsync();
await page.GotoAsync("https://shop.example.com");
await page.Should().HaveWebMcpToolAsync("add-to-cart");
await page.Should().Not.HaveWebMcpToolAsync("admin-refund");

// Video frame rate (RecordVideoFps)
var context = await BrowserContextBuilder.For(browser)
    .WithVideoRecording("./videos")
    .WithVideoFps(50)
    .BuildAsync();

// Cookie helpers on an API request context (IAPIRequestContext cookie API)
await request.SetCookieAsync("session", token, "https://api.example.com");
var session = await request.GetCookieByNameAsync("session");
await request.ClearCookieAsync("session");

// Screencast action decorations styled with CSS (ScreencastActionStyle)
await page.ShowScreencastActionsAsync(new ScreencastActionStyle
{
    Title = "font-size: 32px; background: #333; color: white",
    Highlight = "outline: 2px solid red",
    Point = "width: 12px; height: 12px; border-radius: 50%; background: red"
});
```

`WithWebMcp()` adds `--enable-features=WebMCP` on Chromium (merged into the last
`--enable-features` from `WithArgs`, since Chromium honours only the last one) and the
`dom.modelcontext.*` preferences on Firefox. WebKit has no WebMCP, so `BuildAsync` throws
`NotSupportedException`. Pages register tools on `document.modelContext` in Chromium and on
`navigator.modelContext` in Firefox.

`HaveWebMcpToolAsync` retries in **both** directions until the assertion timeout, because pages
register tools at any time and navigation clears them; a read interrupted by navigation is retried.
If WebMCP isn't enabled, it fails at once with Playwright's message, which names the switch to turn
on. A failure lists the tools that were registered.

`WithVideoFps` needs `WithVideoRecording`; `BuildAsync` throws if no video directory is set.
Firefox and WebKit capture at most 25 fps.

The API cookie helpers mirror the page ones. `SetCookieAsync` takes a required URL, because a
request context has no current page to take the domain from. Without `secure` the cookie is
host-only and secure exactly when the URL is https (Playwright derives it from the scheme); passing
`secure` sets it explicitly but makes it a domain cookie, also sent to subdomains. Removing every cookie is the native
`request.ClearCookiesAsync()`, so the helper for one cookie is named `ClearCookieAsync`. A browser
context's own `context.APIRequest` shares its cookie jar with the pages; a standalone
`playwright.APIRequest.NewContextAsync()` keeps its own.

In the style overload the action title is always shown and `Title` only adds CSS to it;
`Highlight` and `Point` are drawn only when set.

`ShowScreencastActionsAsync(position, durationMs, fontSize)` keeps working: `fontSize` is now sent
as `Style.Title = "font-size: Npx"`, the documented replacement for the deprecated `FontSize`.

### Caveats found while testing 1.64

Verified against Microsoft.Playwright 1.64.1 on Chromium, Firefox and WebKit:

| API | Status |
|---|---|
| `IPage.Webmcp` | **Off by default on every engine.** Chromium needs `--enable-features=WebMCP`, Firefox needs `dom.modelcontext.enabled` and `dom.modelcontext.testing.enabled`, and WebKit doesn't support it. Once enabled, `ToolsAsync`/`CallToolAsync` work on Chromium and Firefox. |
| `RecordVideoFps` / `ScreencastStartOptions.Fps` | Work on all three engines. |
| `ScreencastShowActionsOptions.Style` | Works on all three engines. The deprecated `FontSize` still works in 1.64. |
| `IAPIRequestContext` cookie methods | Work on all three engines; a context-bound request context shares the browser context's cookies. A cookie added with `Url` always gets `Secure` from the URL's scheme, whatever `Secure` says. |

### Breaking changes in Playwright 1.64

- **`IPage.ContentAsync()` / `IFrame.ContentAsync()` were replaced by `ContentAsync(options = null)`.**
  Source-compatible, but binary-breaking: an assembly compiled against Playwright ≤ 1.63 that calls
  `ContentAsync()` throws `MissingMethodException` on 1.64. This library doesn't call it. Rebuild
  your own test projects after upgrading.
- Elements inside hidden iframes now count as hidden for actions, `IsVisibleAsync` and
  `ToBeVisibleAsync`.

### Intentionally not wrapped from 1.64

- `ILocator.Within`, `IPage.GetByRef` — single calls already
- `PageContentOptions.IncludeShadow` — pass it to `ContentAsync` directly
- `IWebMCP.CallToolAsync` — calling a tool is an action with a typed result; call it directly
- `CredentialsCreateOptions.SignCount` / `VirtualCredential.SignCount` — WebAuthn setup, not assertions

## [1.7.0] — 2026-12-11

Requires **Microsoft.Playwright 1.63.0+**. Playwright 1.63 APIs.

```csharp
using Bromine.Playwright.Extensions.Assertions;
using Bromine.Playwright.Extensions.Builders;
using Bromine.Playwright.Extensions.Extensions;

// Per-action aria snapshots and screenshots in the trace (TracingStartOptions, 1.63)
var context = await BrowserContextBuilder.For(browser)
    .WithTracing()
    .WithTracingSnapshots(aria: true, screen: true)
    // Different HTTP Basic logins per origin (HttpCredentialsList, 1.63)
    .WithHttpCredentialsFor("https://api.example.com", "api-user", apiPassword)
    .WithHttpCredentialsFor("https://admin.example.com", "admin", adminPassword)
    .WithHttpCredentials("default-user", defaultPassword)   // fallback for every other origin
    .BuildAsync();

// Run an action and wait until the dialog it opens has been closed (IPage.DialogClosed, 1.63)
page.Dialog += async (_, d) => await d.AcceptAsync();
IDialog dialog = await page.WaitForDialogClosedAsync(() => page.ClickAsync("#delete"));

// Count only visible matches (ILocator.Visible, 1.63)
await page.Locator(".toast").Should().HaveVisibleCountAsync(1);
await page.Locator("li").Visible.Should().HaveCountGreaterThanAsync(3);
```

`WithTracingSnapshots` enables tracing on its own with `WithTracing`'s defaults, or refines flags
already set when called after it, like `WithLiveTracing`. The trace gains `aria/*.json` and
`screenshots/*.png` entries for each action (before, during and after).

`WithHttpCredentialsFor` accepts an origin (scheme, host, optional port) and rejects paths, queries,
fragments, user info and non-http(s) schemes. The origin is normalised the way browsers serialise
it (lower case, punycode host, default port dropped), so it matches Playwright's string comparison.
Calling it again for the same origin replaces the earlier entry. Origin-specific entries win where
they match; credentials from `WithHttpCredentials` become the catch-all for everything else.

`WaitForDialogClosedAsync` subscribes before running the action, so a dialog that opens and closes
straight away is not missed, and it also waits for a dialog opened later (from a timer, say).
Closing the dialog is up to your `page.Dialog` handler. With no handler Playwright dismisses it
automatically, which counts too. It throws `TimeoutException` after `timeoutMs` (0 waits
indefinitely), or after `PlaywrightDefaults.ActionTimeout` when that isn't set. If the page closes
or crashes while waiting, it fails at once with a `PlaywrightException`.

`HaveVisibleCountAsync` delegates to Playwright's `ToHaveCountAsync` on `locator.Visible`, so it
retries the same way. For comparisons, start from `locator.Visible` as shown.

### Caveats found while testing 1.63

Verified against Microsoft.Playwright 1.63.0 on Chromium, Firefox and WebKit:

| API | Status |
|---|---|
| `TracingStartOptions.AriaSnapshots` / `ScreenSnapshots` | Work on all three engines; independent of `Snapshots`. |
| `HttpCredentialsList` | Works and is scoped by origin. **Firefox:** a request to an origin with no matching entry fails navigation with `NS_ERROR_NET_EMPTY_RESPONSE` instead of showing the 401 page. |
| `IPage.DialogClosed` / `IBrowserContext.DialogClosed` | Fire on all engines, including when Playwright auto-dismisses a dialog that has no handler. |
| `ILocator.Visible` | Works; equivalent to `Filter(new() { Visible = true })`. |
| `BrowserContextStorageStateOptions.Opfs` | Saves OPFS files on Chromium and Firefox. On WebKit the page's own OPFS write failed in testing, so there was nothing to save. |

### Breaking changes in Playwright 1.63

None in the .NET surface: 12 members added, nothing removed. Ubuntu 20.04 is no longer supported.

### Intentionally not wrapped from 1.63

- `ILocator.Visible`, `FrameLocator()` without a selector — already a one-property / one-call API
- `BrowserContextStorageStateOptions.Opfs` / `APIRequestContextStorageStateOptions.Opfs` — this
  library has no save-storage-state helper to put it on
- `IAPIRequestContext.Tracing` (not in the release notes) — tracing for API-only contexts; start it
  directly
- `IBrowserContext.DialogClosed` — `WaitForDialogClosedAsync` covers the per-page case

## [1.6.0] — 2026-12-11

Requires **Microsoft.Playwright 1.62.0+**. Playwright 1.62 APIs and count comparisons.

```csharp
using Bromine.Playwright.Extensions.Assertions;
using Bromine.Playwright.Extensions.Extensions;

// Count comparisons (no native Playwright matcher; polled like web-first assertions)
await page.Locator(".result").Should().HaveCountGreaterThanAsync(0);
await page.Locator(".result").Should().HaveCountGreaterThanOrEqualToAsync(10);
await page.Locator(".toast").Should().HaveCountLessThanAsync(3);
await page.Locator(".toast").Should().HaveCountLessThanOrEqualToAsync(2);
await page.Locator("tbody tr").Should().HaveCountBetweenAsync(1, 25);   // inclusive
await page.Locator(".error").Should().Not.HaveCountGreaterThanAsync(0);

// Arbitrary JavaScript predicate on the element (Locator.WaitForFunctionAsync, 1.62)
await page.Locator("#feed").Should().SatisfyAsync("el => el.scrollTop > 0");
await page.Locator("#panel").Should().SatisfyAsync("(el, w) => el.offsetWidth >= w", 320, null);
await page.Locator("#spinner").Should().Not.SatisfyAsync("el => el.classList.contains('spinning')");

// Whole-response duration from IAPIResponse.Timing (1.62)
var response = await request.GetAsync("/api/search?q=x");
await response.Should().RespondWithinAsync(TimeSpan.FromMilliseconds(500));

// WebP screenshots (1.62)
byte[] webp = await page.FullPageScreenshotAsync(ScreenshotType.Webp);
await page.FullPageScreenshotAsync("./shots/home.webp");                 // format from extension
string b64 = await page.ScreenshotToBase64Async(ScreenshotType.Webp);
```

The count assertions retry in **both** directions until the assertion timeout, because elements
are added and removed asynchronously. Negative counts, and `max < min` for `HaveCountBetweenAsync`,
throw `ArgumentOutOfRangeException` when the assertion is built.

`SatisfyAsync` re-evaluates the predicate until it is truthy (negated: falsy). It times out after
`options.Timeout`, or `PlaywrightDefaults.AssertionTimeout` when that isn't set. A predicate that
throws, or a locator matching more than one element (strict mode), fails at once instead of
retrying. The `arg` overload needs the `options` argument (pass `null`) so a `because` string can't
bind to `arg` by accident. Predicates must be **synchronous**: Playwright's `WaitForFunctionAsync`
counts a returned Promise as truthy, so `async el => false` would pass. `SatisfyAsync` rejects a
Promise with an error instead. Plain expressions (`"document.readyState === 'complete'"`) work in
both directions.

`RespondWithinAsync` is checked once. The response has already finished, so the duration can't
change. It measures from request start to the last body byte (`Timing.ResponseEnd`).

### Caveats found while testing 1.62

Verified against Microsoft.Playwright 1.62.0 on Chromium, Firefox and WebKit:

| API | Status |
|---|---|
| `ScreenshotType.Webp` | Works on all three engines. **A `.webp` path alone throws** `unsupported mime type "application/octet-stream"` in the .NET binding, although the release notes say the format is inferred from the extension. Set `Type` too; `FullPageScreenshotAsync(path)` does this for you. |
| `ILocator.WaitForFunctionAsync` | Works on all three engines. Strict mode applies; a predicate that throws fails immediately. **A returned Promise counts as truthy**, so an `async` predicate always passes. |
| `IAPIResponse.Timing` | Works. `DomainLookupStart`/`End` are `-1` for IP-literal hosts. Values are ms relative to `StartTime`. |
| `BrowserContextStorageStateOptions.Credentials` | **Has no effect.** It isn't in the release notes, and with a WebAuthn credential installed, `true` produces exactly the same storage state as `false`, with no credentials in it. |
| `Scroll = ScrollMode.None` on actions | Works. |

### Breaking changes in Playwright 1.62

None in the .NET surface: 35 members added, nothing removed. Behavioural: the clipboard is isolated
from the OS in headless mode, and Debian 11 is no longer supported.

### Intentionally not wrapped from 1.62

- `Scroll` option on actions — a per-call option you pass to Playwright directly; nothing to assert
- `BrowserContextStorageStateOptions.Credentials` — inert in 1.62 (see above); revisit when it works

## [1.5.0] — 2026-09-04

Requires **Microsoft.Playwright 1.61.0+**. Playwright 1.61 APIs.

```csharp
using Bromine.Playwright.Extensions.Assertions;
using Bromine.Playwright.Extensions.Extensions;

// Web storage assertions on page.LocalStorage / page.SessionStorage
await page.Should().HaveLocalStorageItemAsync("session-id");             // present, any value
await page.Should().HaveLocalStorageItemAsync("feature-flag", "on");     // exact value
await page.Should().Not.HaveLocalStorageItemAsync("legacy-token");       // absent
await page.Should().HaveSessionStorageItemAsync("wizard-step", "3");

// Screencast with any ScreencastStartOptions — an explicit video size, quality, OnFrame —
// without a parameter per option
string video = await page.RecordScreencastAsync("./videos/run.webm",
    new ScreencastStartOptions { Size = new() { Width = 1280, Height = 720 } },
    () => page.Locator("#checkout").ClickAsync());

// Action annotations with the pointer cursor marker 1.61 added
await page.ShowScreencastActionsAsync(new ScreencastShowActionsOptions
{
    Cursor = ScreencastCursor.Pointer
});
```

The storage assertions retry in **both** directions until the assertion timeout: storage is
mutable state — apps write and remove items asynchronously — so a later look can change the
outcome either way, unlike the append-only console and page-error assertions.

The options-taking screencast overloads copy the options (the caller's instance is never mutated)
and always write to the `savePath` argument — `options.Path` is overridden — so the file produced
is the one the call names, and the target directory is created as with the simple overloads.

### Caveats found while testing 1.61

Verified against Microsoft.Playwright 1.61.0 on Chromium, Firefox and WebKit:

| API | Status |
|---|---|
| `Page.LocalStorage` / `Page.SessionStorage` | Work fully on all three engines — set/get/items/remove/clear, missing keys read as `null`, state survives same-origin navigation. |
| `ScreencastStartOptions.Size` | Works on all three engines (verified via the WebM headers of the produced videos). |
| `ScreencastShowActionsOptions.Cursor` | Works on all three engines. |
| `IAPIResponse.ServerAddrAsync` | **Returns `null` for `localhost` URLs.** Target `127.0.0.1` or a real host to get an address. |
| `IAPIResponse.SecurityDetailsAsync` | Returns `null` over plain HTTP — only meaningful for HTTPS endpoints. |
| `ScreencastFrame.Timestamp` | Delivered on all engines, but the unit and origin differ per engine (Chromium: Unix epoch ms; Firefox and WebKit: different internal clocks). Don't compare across engines. |

### Breaking changes in Playwright 1.61

None — 1.61 adds 35 members to the .NET surface and removes nothing.

### Intentionally not wrapped from 1.61

- `IBrowserContext.Credentials` (`ICredentials` — WebAuthn passkeys) — virtual-authenticator state
  setup rather than assertions, and historically Chromium-only; revisit if suites start testing
  passkey flows
- `IAPIResponse.ServerAddrAsync` / `SecurityDetailsAsync` — plain one-call getters that Playwright
  already makes ergonomic; nothing for an assertion library to add beyond the caveats above
- `BrowserTypeConnectOverCDPOptions.ArtifactsDir` — the builder wraps launching browsers, not
  remote CDP connection
- `ScreencastStartOptions.OnFrame` / `ScreencastFrame.Timestamp` — event plumbing; pass `OnFrame`
  yourself through the options-taking `StartScreencastAsync` overload if you need it

## [1.4.0] — 2026-09-04

Requires **Microsoft.Playwright 1.60.0+**. Playwright 1.60 APIs.

```csharp
using Bromine.Playwright.Extensions.Extensions;

// Drag-and-drop onto a drop zone. Unlike SetInputFilesAsync this fires real drag events,
// so it works against dropzones with no <input type="file"> behind them.
await page.Locator("#dropzone").DropFilesAsync(["./fixtures/invoice.pdf"]);
await page.Locator("#dropzone").DropFilesAsync([
    new FilePayload { Name = "generated.csv", MimeType = "text/csv", Buffer = bytes }
]);
await page.Locator("#dropzone").DropTextAsync("pasted text");
await page.Locator("#dropzone").DropDataAsync([
    new KeyValuePair<string, string>("text/uri-list", "https://example.com/")
]);

// Outline an element for the duration of an action, so a screencast shows what it acted on
await page.Locator("#total").HighlightWhileAsync(
    () => page.Locator("#checkout").ClickAsync(),
    style: "outline: 3px solid magenta");

// HAR for just one step, rather than the whole session as WithHarRecording gives you
string har = await context.RecordHarAsync("./har/checkout.har", async () =>
{
    await page.Locator("#checkout").ClickAsync();
});

// Or start/stop explicitly, optionally filtered
await context.StartHarRecordingAsync("./har/api.har", urlFilter: "**/api/**");
await page.Locator("#refresh").ClickAsync();
await context.StopHarRecordingAsync();
```

`page.Should().MatchAriaSnapshotAsync(...)` now runs on Playwright's native page-level assertion
instead of snapshotting the `body` locator.

> **Deprecated, not broken (1.4.0):** the `options` parameter should now be
> `PageAssertionsToMatchAriaSnapshotOptions`, matching what the method actually calls. The old
> `LocatorAssertionsToMatchAriaSnapshotOptions` overload still works and still compiles — it is
> marked `[Obsolete]` and forwards to the new one, so you get a warning rather than an error:
>
> ```csharp
> // warns
> .MatchAriaSnapshotAsync(snap, new LocatorAssertionsToMatchAriaSnapshotOptions { Timeout = 5_000 })
> // preferred
> .MatchAriaSnapshotAsync(snap, new PageAssertionsToMatchAriaSnapshotOptions { Timeout = 5_000 })
> ```
>
> `MatchAriaSnapshotAsync(snap)` and `MatchAriaSnapshotAsync(snap, because: "…")` are untouched and
> warning-free — the obsolete overload takes its options parameter as required precisely so those
> calls don't resolve to it.

### Caveats found while testing 1.60

Verified against Microsoft.Playwright 1.60.0 on Chromium, Firefox and WebKit:

| API | Status |
|---|---|
| `LocatorAssertionsToHaveCSSOptions.Pseudo` | **Silently ignored** — the assertion always reads the element's own computed style. Worse than inert: `Pseudo = Before` *passes* against the element's value and *fails* against the real `::before` value, so a test using it passes for the wrong reason. Avoid until fixed. |
| `AriaSnapshotOptions.Boxes` | Inert. Output is byte-identical with `Boxes` on and off, in both modes, page and locator. Not exposed. |
| `Locator.HighlightAsync` / `Tracing.StartHarAsync` | Work, but the returned `IAsyncDisposable` is a no-op stub, so `await using` silently does nothing. Wrapped with explicit scopes (`HighlightWhileAsync`, `RecordHarAsync`) that actually clean up. |
| `Locator.DropAsync` | Works fully — file paths, in-memory `FilePayload`, raw MIME data, and `Position`. |

### Breaking changes in Playwright 1.60

This library uses none of these, so upgrading is safe for it — but your own test code might:

- `ExposeBindingOptions.Handle` removed from both `IPage` and `IBrowserContext` (this is the change
  announced for 1.59 that only actually landed in 1.60)
- `IPage.ExposeBindingAsync(string, Action, options)` and the `IBrowserContext` equivalents removed
- `IBrowserContext.ExposeBindingAsync<T>(string, Func<BindingSource, IJSHandle, T>)` removed
- `ILocator.HighlightAsync()` parameterless overload removed — replaced by the options overload

### Intentionally not wrapped from 1.60

- `IBrowserContext.Download` / `FrameAttached` / `FrameDetached` / `FrameNavigated` / `PageClose` /
  `PageLoad`, and `IBrowser.Context` — events; the library wraps state and assertions, not event
  plumbing, and these are awkward to assert on in CI
- `GetByRoleOptions.Description` — a locator-factory option; this library does not wrap locator
  construction
- `Assertions.Expect(x, message)` — Playwright's new native failure message. Our `because` already
  covers this, and uniformly: it decorates custom assertions like `HaveStatusAsync` too, which the
  native parameter cannot reach
- `Program.RunWithResult`, `Helpers.RegexOptionsExtensions`, `ConnectOverCDPOptions.NoDefaults`,
  `IWebSocketRoute.Protocols`, `WebErrorLocation` — CLI, infrastructure, or areas the library does
  not cover

## [1.3.0] — 2026-08-21

Requires **Microsoft.Playwright 1.59.0+**. Playwright 1.59 APIs.

New assertions and builder options wrapping what 1.59 added.

```csharp
// Console / page-error assertions. The clean-page case — by far the common one — is the
// negation, and it reports immediately rather than waiting out the assertion timeout.
await page.Should().Not.HaveConsoleErrorsAsync();
await page.Should().Not.HavePageErrorsAsync();
await page.Should().Not.HaveConsoleErrorsAsync(sinceNavigationOnly: true);

// Asserting an error *did* happen retries, since it is usually still in flight.
await page.Should().HaveConsoleErrorsAsync();
await page.Should().HavePageErrorsAsync();

// Retried until the assertion timeout, since the message is usually still in flight.
await page.Should().HaveConsoleMessageAsync("checkout complete");

// Whole-page aria snapshot, matched with Playwright's own subset rules
await page.Should().MatchAriaSnapshotAsync("""
                                           - heading "Dashboard" [level=1]
                                           """);

// Navigation / network responses
var response = await page.GotoAsync("/dashboard");
await response.Should()
    .BeOKAsync()
    .HaveStatusAsync(200)
    .HaveHttpVersionAsync("HTTP/1.1");

// Artifacts that survive browser close
await using var result = await PlaywrightBrowserBuilder.Create()
    .WithArtifactsDir("./artifacts")
    .BuildAsync();

// Trace written live instead of zipped on stop
var context = await BrowserContextBuilder.For(result.Browser)
    .WithLiveTracing()
    .BuildAsync();

// Swap identity without discarding the context
await context.SwitchStorageStateAsync("./state/admin.json");

// Resilient selector for a brittle CSS one
string selector = await page.Locator("#main-heading").NormalizedSelectorAsync();

// Response already received? No await.
if (request.HasResponse()) { /* ... */ }
var maybe = await request.GetResponseAsync(timeoutMs: 500);   // null on timeout
```

### Caveats found while testing 1.59

Verified against Microsoft.Playwright 1.59.0 on Chromium, Firefox and WebKit:

| API | Status |
|---|---|
| `AriaSnapshotOptions.Depth` | Only honoured for **page-level `Mode.Ai`** snapshots. Ignored in default mode and for locator snapshots. Use `GetAriaSnapshotForAiAsync(depth:)`. |
| `Screencast.ShowChapterAsync` | Broken in the .NET binding — the driver rejects `Page.overlayChapter`. Not wrapped. |
| `Screencast.ShowOverlayAsync` / `ShowOverlaysAsync` / `HideOverlaysAsync` | Broken in the .NET binding — driver rejects `Page.overlayShow` / `Page.overlaySetVisible`. Not wrapped. |
| `Screencast.ShowActionsAsync` / `HideActionsAsync` | Work. Wrapped as `ShowScreencastActionsAsync` / `HideScreencastActionsAsync`. |

### Intentionally not wrapped

These 1.59 additions are interactive or dev-tooling APIs, outside what a test assertion library
should expose — they need a human, a headed browser, or an open port, and cannot be asserted in
CI. Use them directly off the Playwright objects if you need them.

- `IBrowserContext.Debugger` / `IDebugger` — attaches an interactive debugger
- `IPage.PickLocatorAsync` / `CancelPickLocatorAsync` — interactive locator picker
- `IBrowser.BindAsync` / `UnbindAsync` — exposes the browser to `playwright-cli` over a port
- `ICDPSession.Close` event — Chromium-only, low level
