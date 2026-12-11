using System.IO.Compression;
using Bromine.Playwright.Extensions.Builders;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Builders;

#nullable disable

/// <summary>Builder options backed by Playwright 1.63 APIs: trace snapshots and per-origin HTTP credentials.</summary>
[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
[Parallelizable(ParallelScope.Children)]
public class BrowserContextBuilderPlaywright163Tests
{
    private IPlaywright _playwright;
    private IBrowser _browser;
    private IBrowserContext _context;
    private string _tempDir;

    private static string AuthUrl => $"{TestServerFixture.BaseUrl}/auth/basic";

    [SetUp]
    public async Task SetUp()
    {
        _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        _tempDir = Path.Combine(Path.GetTempPath(), $"pw-163-{Guid.NewGuid()}");
        Directory.CreateDirectory(_tempDir);
    }

    [TearDown]
    public async Task TearDown()
    {
        if (_context != null)
            await _context.CloseAsync();
        if (_browser != null)
            await _browser.CloseAsync();
        _playwright?.Dispose();
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    private async Task<string[]> TraceEntriesAfterAClickAsync()
    {
        var page = await _context.NewPageAsync();
        await page.SetContentAsync("<button>Press me</button>");
        await page.GetByRole(AriaRole.Button).ClickAsync();
        var tracePath = Path.Combine(_tempDir, "trace.zip");
        await _context.Tracing.StopAsync(new TracingStopOptions { Path = tracePath });
        using var zip = ZipFile.OpenRead(tracePath);
        return zip.Entries.Select(e => e.FullName).ToArray();
    }

    private async Task<(int Status, string Body)> GetAuthAsync()
    {
        var page = await _context.NewPageAsync();
        var response = await page.GotoAsync(AuthUrl);
        return (response!.Status, await response.TextAsync());
    }

    // ───────────────────────── WithTracingSnapshots ─────────────────────────

    [Test]
    public async Task WithTracingSnapshots_ShouldRecordAriaAndScreenSnapshotsPerAction()
    {
        _context = await BrowserContextBuilder.For(_browser).WithTracingSnapshots().BuildAsync();

        var entries = await TraceEntriesAfterAClickAsync();

        Assert.That(entries.Any(e => e.StartsWith("aria/") && e.EndsWith(".json")), Is.True, string.Join(", ", entries));
        Assert.That(entries.Any(e => e.StartsWith("screenshots/") && e.EndsWith(".png")), Is.True, string.Join(", ", entries));
    }

    [Test]
    public async Task WithTracingSnapshots_AriaOnly_ShouldNotRecordScreenSnapshots()
    {
        _context = await BrowserContextBuilder.For(_browser).WithTracingSnapshots(aria: true, screen: false).BuildAsync();

        var entries = await TraceEntriesAfterAClickAsync();

        Assert.That(entries.Any(e => e.StartsWith("aria/")), Is.True);
        Assert.That(entries.Any(e => e.StartsWith("screenshots/")), Is.False);
    }

    [Test]
    public async Task WithTracingSnapshots_ScreenOnly_ShouldNotRecordAriaSnapshots()
    {
        _context = await BrowserContextBuilder.For(_browser).WithTracingSnapshots(aria: false, screen: true).BuildAsync();

        var entries = await TraceEntriesAfterAClickAsync();

        Assert.That(entries.Any(e => e.StartsWith("screenshots/")), Is.True);
        Assert.That(entries.Any(e => e.StartsWith("aria/")), Is.False);
    }

    [Test]
    public async Task WithTracing_Alone_ShouldNotRecordPerActionSnapshots()
    {
        _context = await BrowserContextBuilder.For(_browser).WithTracing().BuildAsync();

        var entries = await TraceEntriesAfterAClickAsync();

        Assert.That(entries.Any(e => e.StartsWith("aria/") || e.StartsWith("screenshots/")), Is.False);
    }

    [Test]
    public async Task WithTracingSnapshots_AfterWithTracing_ShouldKeepEarlierFlags()
    {
        // snapshots: false would drop DOM frame snapshots; the refinement must not switch them back on.
        _context = await BrowserContextBuilder.For(_browser)
            .WithTracing(snapshots: false)
            .WithTracingSnapshots(screen: false)
            .BuildAsync();

        var page = await _context.NewPageAsync();
        await page.SetContentAsync("<button>Press me</button>");
        await page.GetByRole(AriaRole.Button).ClickAsync();
        var tracePath = Path.Combine(_tempDir, "trace.zip");
        await _context.Tracing.StopAsync(new TracingStopOptions { Path = tracePath });
        using var zip = ZipFile.OpenRead(tracePath);
        using var reader = new StreamReader(zip.GetEntry("trace.trace")!.Open());
        var trace = await reader.ReadToEndAsync();

        Assert.That(zip.Entries.Any(e => e.FullName.StartsWith("aria/")), Is.True);
        Assert.That(trace, Does.Not.Contain("frame-snapshot"));
    }

    [Test]
    public void WithTracingSnapshots_ShouldReturnSameBuilder()
    {
        var builder = BrowserContextBuilder.For(_browser);

        Assert.That(builder.WithTracingSnapshots(), Is.SameAs(builder));
    }

    // ───────────────────────── WithHttpCredentialsFor ─────────────────────────

    [Test]
    public async Task WithHttpCredentialsFor_ShouldAuthenticate_MatchingOrigin()
    {
        _context = await BrowserContextBuilder.For(_browser)
            .WithHttpCredentialsFor(TestServerFixture.BaseUrl, "alice", "secret")
            .BuildAsync();

        var (status, body) = await GetAuthAsync();

        Assert.That(status, Is.EqualTo(200));
        Assert.That(body, Is.EqualTo("user=alice"));
    }

    [Test]
    public async Task WithHttpCredentialsFor_ShouldNotSendCredentials_ToOtherOrigins()
    {
        _context = await BrowserContextBuilder.For(_browser)
            .WithHttpCredentialsFor("http://other.test", "alice", "secret")
            .BuildAsync();

        var (status, _) = await GetAuthAsync();

        Assert.That(status, Is.EqualTo(401));
    }

    [Test]
    public async Task WithHttpCredentialsFor_CalledTwice_ShouldPickTheMatchingOrigin()
    {
        _context = await BrowserContextBuilder.For(_browser)
            .WithHttpCredentialsFor("http://other.test", "bob", "secret")
            .WithHttpCredentialsFor(TestServerFixture.BaseUrl, "alice", "secret")
            .BuildAsync();

        var (_, body) = await GetAuthAsync();

        Assert.That(body, Is.EqualTo("user=alice"));
    }

    [Test]
    public async Task WithHttpCredentialsFor_ShouldWin_OverOriginlessWithHttpCredentials()
    {
        _context = await BrowserContextBuilder.For(_browser)
            .WithHttpCredentials("fallback", "secret")
            .WithHttpCredentialsFor(TestServerFixture.BaseUrl, "alice", "secret")
            .BuildAsync();

        var (_, body) = await GetAuthAsync();

        Assert.That(body, Is.EqualTo("user=alice"));
    }

    [Test]
    public async Task WithHttpCredentials_ShouldStayTheFallback_ForOriginsWithoutASpecificEntry()
    {
        _context = await BrowserContextBuilder.For(_browser)
            .WithHttpCredentialsFor("http://other.test", "bob", "secret")
            .WithHttpCredentials("fallback", "secret")
            .BuildAsync();

        var (status, body) = await GetAuthAsync();

        Assert.That(status, Is.EqualTo(200));
        Assert.That(body, Is.EqualTo("user=fallback"));
    }

    [Test]
    public async Task WithHttpCredentialsFor_ShouldAcceptTrailingSlash()
    {
        _context = await BrowserContextBuilder.For(_browser)
            .WithHttpCredentialsFor(TestServerFixture.BaseUrl + "/", "alice", "secret")
            .BuildAsync();

        var (_, body) = await GetAuthAsync();

        Assert.That(body, Is.EqualTo("user=alice"));
    }

    [Test]
    public async Task WithHttpCredentialsFor_SameOriginTwice_ShouldUseTheLastCall()
    {
        _context = await BrowserContextBuilder.For(_browser)
            .WithHttpCredentialsFor(TestServerFixture.BaseUrl, "first", "secret")
            .WithHttpCredentialsFor(TestServerFixture.BaseUrl + "/", "second", "secret")
            .BuildAsync();

        var (_, body) = await GetAuthAsync();

        Assert.That(body, Is.EqualTo("user=second"));
    }

    [Test]
    public async Task WithHttpCredentialsFor_ShouldMatch_UppercaseOrigin()
    {
        _context = await BrowserContextBuilder.For(_browser)
            .WithHttpCredentialsFor(TestServerFixture.BaseUrl.ToUpperInvariant(), "alice", "secret")
            .BuildAsync();

        var (_, body) = await GetAuthAsync();

        Assert.That(body, Is.EqualTo("user=alice"));
    }

    [TestCase("not a url")]
    [TestCase("api.example.com")]
    [TestCase("ftp://example.com")]
    [TestCase("https://example.com/api")]
    [TestCase("https://example.com/?q=1")]
    [TestCase("https://example.com/#frag")]
    [TestCase("https://user:pw@example.com")]
    public void WithHttpCredentialsFor_ShouldReject_NonOriginValues(string origin)
    {
        var builder = BrowserContextBuilder.For(_browser);

        Assert.Throws<ArgumentException>(() => builder.WithHttpCredentialsFor(origin, "u", "p"));
    }

    [Test]
    public async Task WithHttpCredentials_Alone_ShouldStillWork()
    {
        _context = await BrowserContextBuilder.For(_browser).WithHttpCredentials("solo", "secret").BuildAsync();

        var (_, body) = await GetAuthAsync();

        Assert.That(body, Is.EqualTo("user=solo"));
    }
}
