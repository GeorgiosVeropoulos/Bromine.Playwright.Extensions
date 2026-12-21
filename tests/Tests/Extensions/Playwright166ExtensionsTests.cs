using System.Text.Json;
using Bromine.Playwright.Extensions.Extensions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Extensions;

#nullable disable

/// <summary>Context, page, locator and WebSocket helpers backed by Playwright 1.66 APIs.</summary>
public class Playwright166ExtensionsTests(BrowserType browser) : TestBase(browser)
{
    private string _tempDir;

    [SetUp]
    public void CreateTempDir()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"pw-166-{Guid.NewGuid():N}");
    }

    [TearDown]
    public void DeleteTempDir()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    // ───────────────────────── NewBackgroundPageAsync ─────────────────────────

    // Usability only: headless pages all report visible and focused, so Background itself can't be observed here.
    [Test]
    public async Task NewBackgroundPageAsync_ShouldOpenAUsablePage_InTheSameContext()
    {
        var background = await Context.NewBackgroundPageAsync();

        Assert.That(Context.Pages, Does.Contain(background));
        await background.GotoAsync("/about.html");
        Assert.That(background.Url, Does.EndWith("/about.html"));
    }

    // ───────────────────────── UseHttpCredentialsAsync ─────────────────────────

    [Test]
    public async Task UseHttpCredentialsAsync_ShouldAuthenticate_LaterRequests()
    {
        await Context.UseHttpCredentialsAsync("alice", "pw");

        var response = await Page.GotoAsync("/auth/basic");

        Assert.That(response!.Status, Is.EqualTo(200));
        Assert.That(await response.TextAsync(), Is.EqualTo("user=alice"));
    }

    [Test]
    public async Task UseHttpCredentialsAsync_PerOrigin_ShouldSendTheMatchingEntry()
    {
        await Context.UseHttpCredentialsAsync(
            new HttpCredentials { Username = "carol", Password = "pw", Origin = "http://other.example" },
            new HttpCredentials { Username = "bob", Password = "pw", Origin = TestServerFixture.BaseUrl });

        var response = await Page.GotoAsync("/auth/basic");

        Assert.That(await response!.TextAsync(), Is.EqualTo("user=bob"));
    }

    // ───────────────────────── StartHarRecordingWithResourcesAsync ─────────────────────────

    [Test]
    public async Task StartHarRecordingWithResourcesAsync_ShouldWriteBodiesAsSeparateFiles()
    {
        var harPath = Path.Combine(_tempDir, "net.har");
        var resources = Path.Combine(_tempDir, "res");

        await Context.StartHarRecordingWithResourcesAsync(harPath, resources, HarContentPolicy.Attach);
        await Page.GotoAsync("/api/users");
        await Context.StopHarRecordingAsync();

        Assert.That(Directory.GetFiles(resources), Is.Not.Empty, "the response body should be written under resourcesDir");

        using var har = JsonDocument.Parse(await File.ReadAllTextAsync(harPath));
        var content = har.RootElement.GetProperty("log").GetProperty("entries").EnumerateArray()
            .Single(e => e.GetProperty("request").GetProperty("url").GetString()!.EndsWith("/api/users"))
            .GetProperty("response").GetProperty("content");
        Assert.That(content.TryGetProperty("_file", out _), Is.True, "the body should be referenced as a file");
        Assert.That(content.TryGetProperty("text", out _), Is.False, "the body should not be inlined");
    }

    // ───────────────────────── GetAriaSnapshotJsonAsync ─────────────────────────

    [Test]
    public async Task Page_GetAriaSnapshotJsonAsync_ShouldReturnStructuredNodes()
    {
        var snapshot = await Page.GetAriaSnapshotJsonAsync();

        Assert.That(snapshot.ValueKind, Is.EqualTo(JsonValueKind.Array));
        var heading = snapshot.EnumerateArray().First(n => n.GetProperty("role").GetString() == "heading");
        Assert.That(heading.GetProperty("name").GetString(), Is.EqualTo("Welcome to Bromine Testing"));
    }

    [Test]
    public async Task GetAriaSnapshotJsonAsync_Boxes_ShouldAddBoundingBoxes()
    {
        var plain = (await Page.GetAriaSnapshotJsonAsync()).GetRawText();
        var withBoxes = (await Page.GetAriaSnapshotJsonAsync(boxes: true)).GetRawText();

        Assert.That(withBoxes.Length, Is.GreaterThan(plain.Length));
    }

    [Test]
    public async Task GetAriaSnapshotJsonAsync_Depth_ShouldOnlyApplyInAiMode()
    {
        // Pins the 1.66 behaviour, as for the text snapshot: depth is ignored in the default mode.
        var defaultFull = (await Page.GetAriaSnapshotJsonAsync()).GetRawText();
        var defaultShallow = (await Page.GetAriaSnapshotJsonAsync(depth: 1)).GetRawText();
        var aiFull = (await Page.GetAriaSnapshotJsonAsync(mode: AriaSnapshotMode.Ai)).GetRawText();
        var aiShallow = (await Page.GetAriaSnapshotJsonAsync(depth: 1, mode: AriaSnapshotMode.Ai)).GetRawText();

        Assert.That(defaultShallow, Is.EqualTo(defaultFull));
        Assert.That(aiShallow.Length, Is.LessThan(aiFull.Length));
    }

    [Test]
    public async Task Locator_GetAriaSnapshotJsonAsync_ShouldScopeToTheElement()
    {
        var page = (await Page.GetAriaSnapshotJsonAsync()).GetRawText();
        var heading = await Page.GetByTestId("heading").GetAriaSnapshotJsonAsync();

        Assert.That(heading.ValueKind, Is.EqualTo(JsonValueKind.Array));
        Assert.That(heading.GetRawText(), Does.Contain("Welcome to Bromine Testing"));
        Assert.That(heading.GetRawText().Length, Is.LessThan(page.Length));
    }

    // ───────────────────────── WebSocket text-frame waits ─────────────────────────

    private async Task<IWebSocket> OpenEchoSocketAsync()
    {
        var url = TestServerFixture.BaseUrl.Replace("http://", "ws://") + "/ws";
        var ws = await Page.RunAndWaitForWebSocketAsync(() =>
            Page.EvaluateAsync("url => { window.__ws = new WebSocket(url); return new Promise(r => window.__ws.onopen = r); }", url));
        return ws;
    }

    [Test]
    public async Task RunAndWaitForTextReceivedAsync_ShouldReturnTheMatchingReply()
    {
        var ws = await OpenEchoSocketAsync();

        var reply = await ws.RunAndWaitForTextReceivedAsync(
            () => Page.EvaluateAsync("() => { window.__ws.send('noise'); window.__ws.send('hello'); }"),
            "hello");

        Assert.That(reply, Is.EqualTo("echo:hello"));
    }

    [Test]
    public async Task RunAndWaitForTextSentAsync_ShouldReturnTheMatchingFrame()
    {
        var ws = await OpenEchoSocketAsync();

        var sent = await ws.RunAndWaitForTextSentAsync(
            () => Page.EvaluateAsync("() => window.__ws.send('ping-42')"),
            "ping");

        Assert.That(sent, Is.EqualTo("ping-42"));
    }

    [Test]
    public async Task WaitForTextReceivedAsync_ShouldSeeAFrameArrivingLater()
    {
        var ws = await OpenEchoSocketAsync();
        await Page.EvaluateAsync("() => setTimeout(() => window.__ws.send('later'), 300)");

        var reply = await ws.WaitForTextReceivedAsync("later");
        var sent = await ws.RunAndWaitForTextSentAsync(() => Page.EvaluateAsync("() => window.__ws.send('x')"), "x");

        Assert.That(reply, Is.EqualTo("echo:later"));
        Assert.That(sent, Is.EqualTo("x"));
    }

    [Test]
    public async Task TextFrameWaits_ShouldRejectNullSubstring_BeforeWaiting()
    {
        var ws = await OpenEchoSocketAsync();

        Assert.ThrowsAsync<ArgumentNullException>(async () => await ws.WaitForTextReceivedAsync((string)null));
        Assert.ThrowsAsync<ArgumentNullException>(async () => await ws.WaitForTextSentAsync((string)null));
        Assert.ThrowsAsync<ArgumentNullException>(async () => await ws.RunAndWaitForTextReceivedAsync(() => Task.CompletedTask, (string)null));
        Assert.ThrowsAsync<ArgumentNullException>(async () => await ws.RunAndWaitForTextSentAsync(() => Task.CompletedTask, (string)null));
        Assert.ThrowsAsync<ArgumentNullException>(async () => await ws.WaitForTextReceivedAsync((Func<string, bool>)null));
        Assert.ThrowsAsync<ArgumentNullException>(async () => await ws.WaitForTextSentAsync((Func<string, bool>)null));
        Assert.ThrowsAsync<ArgumentNullException>(async () => await ws.RunAndWaitForTextReceivedAsync(() => Task.CompletedTask, (Func<string, bool>)null));
        Assert.ThrowsAsync<ArgumentNullException>(async () => await ws.RunAndWaitForTextSentAsync(() => Task.CompletedTask, (Func<string, bool>)null));
    }

    [Test]
    public async Task RunAndWaitForTextReceivedAsync_WithMatch_ShouldSkipFramesThatDontMatch()
    {
        var ws = await OpenEchoSocketAsync();

        var reply = await ws.RunAndWaitForTextReceivedAsync(
            () => Page.EvaluateAsync("() => { window.__ws.send('Status: pending'); window.__ws.send('STATUS: READY'); }"),
            text => text.Contains("ready", StringComparison.OrdinalIgnoreCase));

        Assert.That(reply, Is.EqualTo("echo:STATUS: READY"));
    }

    [Test]
    public async Task RunAndWaitForTextSentAsync_WithMatch_ShouldAcceptARegex()
    {
        var ws = await OpenEchoSocketAsync();
        var orderId = new System.Text.RegularExpressions.Regex(@"^order-\d+$");

        var sent = await ws.RunAndWaitForTextSentAsync(
            () => Page.EvaluateAsync("() => { window.__ws.send('order-abc'); window.__ws.send('order-42'); }"),
            orderId.IsMatch);

        Assert.That(sent, Is.EqualTo("order-42"));
    }

    [Test]
    public async Task WaitForTextReceivedAsync_WithMatch_ShouldSeeAFrameArrivingLater()
    {
        var ws = await OpenEchoSocketAsync();
        await Page.EvaluateAsync("() => setTimeout(() => window.__ws.send('later-7'), 300)");

        var reply = await ws.WaitForTextReceivedAsync(text => text.EndsWith("-7"));

        Assert.That(reply, Is.EqualTo("echo:later-7"));
    }

    [Test]
    public async Task WaitForTextSentAsync_WithMatch_ShouldSurfaceAnExceptionFromTheMatch()
    {
        var ws = await OpenEchoSocketAsync();
        await Page.EvaluateAsync("() => setTimeout(() => window.__ws.send('boom'), 200)");

        var timer = System.Diagnostics.Stopwatch.StartNew();

        var ex = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await ws.WaitForTextSentAsync(_ => throw new InvalidOperationException("bad match"), timeoutMs: 3_000));

        Assert.That(ex!.Message, Is.EqualTo("bad match"));
        Assert.That(timer.ElapsedMilliseconds, Is.LessThan(2_500), "the exception should end the wait, not the timeout");
    }

    [Test]
    public async Task WaitForTextSentAsync_ShouldTimeOut_WhenNothingMatches()
    {
        var ws = await OpenEchoSocketAsync();

        Assert.ThrowsAsync<TimeoutException>(async () => await ws.WaitForTextSentAsync("never", timeoutMs: 300));
    }
}
