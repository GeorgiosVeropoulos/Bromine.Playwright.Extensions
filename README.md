# Bromine.Playwright.Extensions

[![NuGet](https://img.shields.io/nuget/v/Bromine.Playwright.Extensions?logo=nuget&label=NuGet)](https://www.nuget.org/packages/Bromine.Playwright.Extensions)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Bromine.Playwright.Extensions?logo=nuget&label=Downloads)](https://www.nuget.org/packages/Bromine.Playwright.Extensions)
[![CI](https://github.com/GeorgiosVeropoulos/Bromine.Playwright.Extensions/actions/workflows/ci.yml/badge.svg)](https://github.com/GeorgiosVeropoulos/Bromine.Playwright.Extensions/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/GeorgiosVeropoulos/Bromine.Playwright.Extensions/graph/badge.svg)](https://codecov.io/gh/GeorgiosVeropoulos/Bromine.Playwright.Extensions)
[![GitHub Release](https://img.shields.io/github/v/release/GeorgiosVeropoulos/Bromine.Playwright.Extensions?logo=github&label=Release)](https://github.com/GeorgiosVeropoulos/Bromine.Playwright.Extensions/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Changelog](https://img.shields.io/badge/Changelog-per%20Playwright%20version-blue)](CHANGELOG.md)

A Playwright extensions library for .NET providing **fluent assertions** (`.Should()`), **browser/context builder patterns**, and **enhanced Page/Locator extension methods** for E2E test automation.

## Installation

```bash
dotnet add package Bromine.Playwright.Extensions
```

Or add to your `.csproj`:

```xml
<PackageReference Include="Bromine.Playwright.Extensions" Version="1.10.0" />
```

---

## Features

### 1. Fluent Assertions — `.Should()`

Chain-able, readable assertions for `ILocator`, `IPage`, `IAPIResponse`, `IResponse` and `IAPIRequestContext`.

```csharp
using Bromine.Playwright.Extensions.Assertions;

// Locator assertions
await page.Locator("#submit-btn").Should()
    .BeVisibleAsync()
    .HaveCountAsync(1)
    .HaveTextAsync("Submit");

// Negated assertions
await page.Locator(".spinner").Should().Not.BeVisibleAsync();
await page.Locator("#old-element").Should().Not.HaveTextAsync("deprecated");

// Chaining multiple assertions
await page.Locator("#submit-btn").Should()
    .BeVisibleAsync()
    .Not.BeEnabledAsync();

// "because" messages for better failure diagnostics
await page.Locator("#submit-btn").Should()
    .BeVisibleAsync(because: "the form should be loaded")
    .BeEnabledAsync(because: "the user has filled all required fields");

// Page assertions
await page.Should().HaveTitleAsync("Dashboard");
await page.Should().HaveURLAsync("https://example.com/dashboard");

// Response assertions — fully chainable, same pattern as locator assertions
var response = await request.GetAsync("/api/users");
await response.Should()
    .BeOKAsync()
    .HaveStatusAsync(200)
    .HaveHeaderValueAsync("Content-Type", "application/json")
    .BodyContainsAsync("Alice");

// Negated
await response.Should().Not.BeOKAsync();

// With because messages
await response.Should()
    .BeOKAsync(because: "the users endpoint should be healthy")
    .BodyContainsAsync("Alice", because: "Alice should be in the user list");

// Retry a block of assertions until it all passes (Playwright 1.66+). A response never changes,
// so re-send the request on each attempt:
await request.Should().EventuallyRespondAsync(
    r => r.GetAsync("/api/status"),
    res => res.Should().BeOKAsync().BodyContainsAsync("ready"),
    timeout: TimeSpan.FromSeconds(60));

await page.Should().AllPassAsync(async p =>
{
    await p.Locator("#refresh").ClickAsync();
    await p.Locator(".row").Should().HaveCountAsync(3);
});
```

### 2. Browser Builder Pattern

Create Playwright browser instances with a fluent API — no more remembering option class hierarchies.

```csharp
using Bromine.Playwright.Extensions.Builders;

// Simple headless Chromium
var (playwright, browser) = await PlaywrightBrowserBuilder.Create()
    .WithChromium()
    .Headless()
    .BuildAsync();

// Headed Firefox with slow motion for debugging
var result = await PlaywrightBrowserBuilder.Create()
    .WithFirefox()
    .Headed()
    .WithSlowMotion(100)
    .WithTimeout(15_000)
    .BuildAsync();

// Chrome channel with proxy
var result = await PlaywrightBrowserBuilder.Create()
    .WithChromium()
    .WithChannel("chrome")
    .Headless()
    .WithProxy("http://proxy.company.com:8080")
    .BuildAsync();

// Clean disposal
await using var browserSession = await PlaywrightBrowserBuilder.Create()
    .WithChromium()
    .Headless()
    .BuildAsync();
// browserSession.Browser and browserSession.Playwright are available
// both get cleaned up on DisposeAsync
```

### 3. Browser Context Builder

Build `IBrowserContext` instances with all options via fluent API.

```csharp
using Bromine.Playwright.Extensions.Builders;

// Desktop context with full options
var context = await BrowserContextBuilder.For(browser)
    .WithViewport(1920, 1080)
    .BypassCSP()
    .WithPermissions("clipboard-read", "clipboard-write")
    .WithHttpCredentials("admin", "password123")
    .WithLocale("en-US")
    .WithTimezone("Europe/Athens")
    .AcceptDownloads()
    .WithDefaultTimeout(30_000)
    .WithDefaultNavigationTimeout(30_000)
    .BuildAsync();

// Mobile emulation
var mobileContext = await BrowserContextBuilder.For(browser)
    .WithDevice(playwright.Devices["iPhone 13"])
    .AsMobile()
    .WithPermissions("geolocation")
    .WithGeolocation(37.9838f, 23.7275f)  // Athens
    .BuildAsync();

// With HAR + Video recording + Tracing
var debugContext = await BrowserContextBuilder.For(browser)
    .WithViewport(1920, 1080)
    .WithHarRecording("./traces/network.har", omitContent: true)
    .WithVideoRecording("./traces/videos", width: 1920, height: 1080)
    .WithTracing(screenshots: true, snapshots: true, sources: true)
    .BuildAsync();

// With offline mode & storage state
var offlineContext = await BrowserContextBuilder.For(browser)
    .Offline()
    .WithStorageState("./auth-state.json")
    .BuildAsync();
```

### 4. Page Extensions

Enhanced `IPage` extension methods for common operations.

```csharp
using Bromine.Playwright.Extensions.Extensions;

// Navigation
await page.NavigateAndWaitAsync("https://example.com");
await page.NavigateAndWaitForDomAsync("https://example.com");
await page.ReloadAndWaitAsync();
await page.WaitForUrlContainingAsync("/dashboard");
await page.WaitForStableStateAsync();

// Cookies
var cookie = await page.GetCookieByNameAsync("session_id");
await page.SetCookieAsync("my_cookie", "value123", domain: ".example.com");
await page.ClearCookiesAsync();

// Screenshots
var bytes = await page.FullPageScreenshotAsync();
await page.FullPageScreenshotAsync("/path/to/screenshot.png");
var base64 = await page.ScreenshotToBase64Async();

// Safe interactions
bool clicked = await page.TryClickAsync(".optional-banner-dismiss");
string? text = await page.GetVisibleTextAsync(".user-greeting");

// Scrolling
await page.ScrollToBottomAsync();
await page.ScrollToTopAsync();

// Downloads
string filePath = await page.ClickAndDownloadAsync("#export-btn", "./downloads");

// Console and page errors (Playwright 1.59+)
var messages = await page.GetConsoleMessagesAsync();
var errors = await page.GetConsoleErrorsAsync(sinceNavigationOnly: true);
await page.ClearConsoleAsync();

// Aria snapshots (Playwright 1.59+)
string snapshot = await page.GetAriaSnapshotAsync();
string forAi = await page.GetAriaSnapshotForAiAsync(depth: 2);

// Screencast (Playwright 1.59+)
string video = await page.RecordScreencastAsync("./videos/checkout.webm", async () =>
{
    await page.Locator("#checkout").ClickAsync();
});
```

### 5. Global Configuration

Set default timeouts once at test startup.

```csharp
using Bromine.Playwright.Extensions.Configuration;

// In your [BeforeTestRun] or setup
PlaywrightDefaults.AssertionTimeout = 10_000;    // 10s for assertions  (default: 5s)
PlaywrightDefaults.NavigationTimeout = 60_000;   // 60s for navigation (default: 30s)
PlaywrightDefaults.ActionTimeout = 15_000;       // 15s for actions    (default: 15s)
PlaywrightDefaults.DefaultRetryCount = 3;        // 3 retry attempts   (default: 3)
PlaywrightDefaults.RetryDelayMs = 500;           // 500ms between retries (default: 500ms)

// Reset to defaults
PlaywrightDefaults.Reset();
```

### 6. What's new per Playwright version

The APIs added for each Playwright release (1.59 onwards), the caveats found while testing them,
upstream breaking changes, and what was intentionally not wrapped are in
[CHANGELOG.md](CHANGELOG.md).

---

## Static Analysis — Unawaited Assertion Detection

This package ships with a **built-in Roslyn analyzer** (`BROE101`) that produces a **compile error** if you forget to `await` a fluent assertion chain.

```csharp
// ❌ BROE101: This fluent assertion chain is not awaited and will never execute.
locator.Should().BeVisibleAsync();

// ✅ Correct
await locator.Should().BeVisibleAsync();
```

No configuration needed — the analyzer is bundled in the NuGet package and activates automatically.

---

## Running Tests

```bash
# Build
dotnet build -c Release

# Install Playwright browsers
pwsh tests/bin/Release/net8.0/playwright.ps1 install chromium --with-deps

# Run tests
dotnet test tests/Bromine.Playwright.Extensions.Tests.csproj -c Release --no-build
```

> Tests run **headed** locally and **headless** in CI (detected via the `CI` environment variable).

---

## CI / CD

### Pipelines

| Workflow | Trigger | Description |
|---|---|---|
| **CI** | Push / PR to `main` | Build → Install browsers → Run tests |
| **Publish** | Tag push (`v*`) | Run tests → Pack → Push to nuget.org → GitHub Release |
| **Update Playwright** | Weekly (Monday 8 AM UTC) | Check for new Playwright version → Update → Test → Open PR |

### Publishing a New Version

Use an **annotated** tag (`-a`). Its message becomes the release notes:

```bash
git tag -a v1.1.0 -m "Updated Microsoft.Playwright to 1.57.0"
```

```bash
git push origin v1.1.0
```

The tag version (`1.1.0`) becomes the NuGet package version automatically, and the tag message
becomes both the GitHub Release body and the package's release notes on nuget.org. Tests must
pass before the package is published.

For a longer note, pass `-m` more than once — each becomes its own paragraph:

```bash
git tag -a v1.1.0 -m "Updated Microsoft.Playwright to 1.57.0" -m "Adds the ContainClassAsync(IEnumerable<string>) overload."
```

A plain `git tag v1.1.0` (lightweight) still works, but it carries no message — the release
notes silently fall back to the tagged commit's message instead.

Tags are only safe to replace **before** they are pushed:

```bash
git tag -f -a v1.1.0 -m "New message"
```

Once a tag is pushed the publish runs, and a NuGet version can never be reused — only delisted.

### Setup

Publishing uses [NuGet Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing), so no API key is stored:

1. On [nuget.org/account/trustedpublishing](https://www.nuget.org/account/trustedpublishing), add a GitHub Actions policy for this repository with workflow file `publish.yml`.
2. Add the nuget.org profile name (not email) as the `NUGET_USER` repository secret (Settings → Secrets → Actions).

The workflow's `NuGet/login` step exchanges the run's OIDC token for a key valid about an hour.

Fallback: if that login fails, the push uses the `NUGET_API_KEY` repository secret when it is set,
with a warning in the run. nuget.org limits API keys to 30 days, so treat the secret as temporary.

---

## Building & Packing Locally

### Build

```bash
dotnet build -c Release
```

### Pack

```bash
dotnet pack src/Bromine.Playwright.Extensions.csproj -c Release -o ./nupkgs
```

The `.nupkg` includes the library DLL, XML docs, and the bundled Roslyn analyzer.

### Install Locally in Another Project

```bash
# Add the local folder as a NuGet source (once)
dotnet nuget add source /path/to/nupkgs --name LocalBromine

# Install
dotnet add package Bromine.Playwright.Extensions --version 1.10.0
```

---

## Requirements

- .NET 8.0+
- Microsoft.Playwright 1.66.1+

## Contributing

Issues and pull requests are welcome — see [CONTRIBUTING.md](CONTRIBUTING.md) for the dev setup,
how to run the cross-engine test suite, and the design rules the library follows.

## License

MIT

