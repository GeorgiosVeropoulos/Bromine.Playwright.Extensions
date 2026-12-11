using Bromine.Playwright.Extensions.Assertions;
using Bromine.Playwright.Extensions.Builders;
using Bromine.Playwright.Extensions.Configuration;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Should;

#nullable disable

/// <summary>WebMCP needs launch-time switches, so these launch their own browser per engine.</summary>
[TestFixture("chromium")]
[TestFixture("firefox")]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class PageShouldWebMcpTests
{
    private readonly string _engine;
    private PlaywrightBrowserResult _result;
    private IPage _page;

    public PageShouldWebMcpTests(string engine) => _engine = engine;

    // Chromium exposes document.modelContext, Firefox navigator.modelContext.
    private const string ModelContext = "(navigator.modelContext ?? document.modelContext)";

    [SetUp]
    public async Task SetUp()
    {
        PlaywrightDefaults.Reset();
        PlaywrightDefaults.AssertionTimeout = 2_000;
        var builder = PlaywrightBrowserBuilder.Create().WithWebMcp();
        builder = _engine == "firefox" ? builder.WithFirefox() : builder.WithChromium();
        try
        {
            _result = await builder.BuildAsync();
        }
        catch (PlaywrightException ex) when (ex.Message.Contains("Executable doesn't exist"))
        {
            Assert.Ignore($"{_engine} is not installed.");
        }
        _page = await _result.Browser.NewPageAsync();
        await _page.GotoAsync(TestServerFixture.BaseUrl + "/");
    }

    [TearDown]
    public async Task TearDown()
    {
        if (_result != null)
            await _result.DisposeAsync();
    }

    private Task RegisterAsync(string name, int delayMs = 0) => _page.EvaluateAsync(
        $"([n, d]) => setTimeout(() => {ModelContext}.registerTool({{ name: n, description: 'test tool', inputSchema: {{ type: 'object' }}, execute: async () => ({{}}) }}), d)",
        new object[] { name, delayMs });

    [Test]
    public async Task HaveWebMcpToolAsync_ShouldPass_WhenToolIsRegistered()
    {
        await RegisterAsync("search");

        await _page.Should().HaveWebMcpToolAsync("search");
    }

    [Test]
    public async Task HaveWebMcpToolAsync_ShouldPoll_UntilToolIsRegistered()
    {
        await RegisterAsync("late", delayMs: 400);

        await _page.Should().HaveWebMcpToolAsync("late");
    }

    [Test]
    public async Task HaveWebMcpToolAsync_ShouldThrow_ListingRegisteredTools()
    {
        await RegisterAsync("search");
        await RegisterAsync("checkout");

        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await _page.Should().HaveWebMcpToolAsync("refund"));

        Assert.That(ex!.Message, Does.Contain("to have WebMCP tool 'refund'"));
        Assert.That(ex.Message, Does.Contain("search"));
        Assert.That(ex.Message, Does.Contain("checkout"));
    }

    [Test]
    public void HaveWebMcpToolAsync_ShouldSayNone_WhenNothingIsRegistered()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await _page.Should().HaveWebMcpToolAsync("search"));

        Assert.That(ex!.Message, Does.Contain("registered tools were: none"));
    }

    [Test]
    public async Task HaveWebMcpToolAsync_Not_ShouldPass_WhenToolIsAbsent()
    {
        await RegisterAsync("search");

        await _page.Should().Not.HaveWebMcpToolAsync("refund");
    }

    [Test]
    public async Task HaveWebMcpToolAsync_Not_ShouldThrow_WhenToolIsRegistered()
    {
        await RegisterAsync("search");

        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await _page.Should().Not.HaveWebMcpToolAsync("search"));

        Assert.That(ex!.Message, Does.Contain("not to have WebMCP tool 'search'"));
    }

    [Test]
    public async Task HaveWebMcpToolAsync_Not_ShouldPoll_UntilNavigationClearsTools()
    {
        await RegisterAsync("search");
        await _page.Should().HaveWebMcpToolAsync("search");
        await _page.EvaluateAsync("() => setTimeout(() => location.reload(), 300)");

        await _page.Should().Not.HaveWebMcpToolAsync("search");
    }

    [Test]
    public async Task HaveWebMcpToolAsync_ShouldChain()
    {
        await RegisterAsync("search");
        await RegisterAsync("checkout");

        await _page.Should().HaveWebMcpToolAsync("search").HaveWebMcpToolAsync("checkout").Not.HaveWebMcpToolAsync("refund");
    }

    [Test]
    public void HaveWebMcpToolAsync_ShouldReject_BlankName()
    {
        Assert.Throws<ArgumentException>(() => _page.Should().HaveWebMcpToolAsync(" "));
    }
}

/// <summary>Behaviour without WebMCP enabled, and the builder switch itself.</summary>
public class WebMcpBuilderTests : TestBase
{
    public WebMcpBuilderTests(BrowserType browser) : base(browser) { }

    [Test]
    public void HaveWebMcpToolAsync_ShouldFailFast_WithPlaywrightsMessage_WhenWebMcpIsOff()
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        var ex = Assert.ThrowsAsync<PlaywrightException>(async () => await Page.Should().HaveWebMcpToolAsync("search"));

        Assert.That(ex!.Message, Does.Contain("WebMCP"));
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(PlaywrightDefaults.AssertionTimeout / 2));
    }

    [Test]
    public void WithWebMcp_OnWebkit_ShouldThrowNotSupported_BeforeLaunching()
    {
        Assert.ThrowsAsync<NotSupportedException>(async () =>
            await PlaywrightBrowserBuilder.Create().WithWebkit().WithWebMcp().BuildAsync());
    }

    [Test]
    public async Task WithWebMcp_ShouldStillEnableWebMcp_AlongsideOtherEnableFeaturesArgs()
    {
        await using var result = await PlaywrightBrowserBuilder.Create()
            .WithChromium()
            .WithArgs("--enable-features=NetworkService", "--enable-features=ParallelDownloading")
            .WithWebMcp()
            .BuildAsync();
        var page = await result.Browser.NewPageAsync();
        await page.GotoAsync(TestServerFixture.BaseUrl + "/");

        Assert.That(await page.EvaluateAsync<string>("typeof document.modelContext"), Is.EqualTo("object"));
    }

    [Test]
    public async Task WithWebMcp_False_ShouldLeaveWebMcpOff()
    {
        await using var result = await PlaywrightBrowserBuilder.Create().WithChromium().WithWebMcp(false).BuildAsync();
        var page = await result.Browser.NewPageAsync();

        Assert.ThrowsAsync<PlaywrightException>(async () => await page.Webmcp.ToolsAsync());
    }
}

/// <summary>The Chromium switch merge itself; Chromium honours only the last --enable-features.</summary>
[TestFixture]
public class WebMcpFeatureArgTests
{
    [Test]
    public void ShouldAddTheSwitch_WhenNoArgsAreGiven()
    {
        Assert.That(PlaywrightBrowserBuilder.WithWebMcpFeature(null), Is.EqualTo(new[] { "--enable-features=WebMCP" }));
    }

    [Test]
    public void ShouldKeepOtherArgs_AndAppendTheSwitch()
    {
        Assert.That(PlaywrightBrowserBuilder.WithWebMcpFeature(new[] { "--mute-audio" }),
            Is.EqualTo(new[] { "--mute-audio", "--enable-features=WebMCP" }));
    }

    [Test]
    public void ShouldMergeIntoAnExistingSwitch_KeepingItsFeatures()
    {
        Assert.That(PlaywrightBrowserBuilder.WithWebMcpFeature(new[] { "--enable-features=NetworkService" }),
            Is.EqualTo(new[] { "--enable-features=NetworkService,WebMCP" }));
    }

    [Test]
    public void ShouldMergeIntoTheLastSwitch_WhenThereAreSeveral()
    {
        Assert.That(PlaywrightBrowserBuilder.WithWebMcpFeature(new[] { "--enable-features=A", "--mute-audio", "--enable-features=B" }),
            Is.EqualTo(new[] { "--enable-features=A", "--mute-audio", "--enable-features=B,WebMCP" }));
    }

    [Test]
    public void ShouldNotDuplicate_WhenWebMcpIsAlreadyListed()
    {
        Assert.That(PlaywrightBrowserBuilder.WithWebMcpFeature(new[] { "--enable-features=WebMCP,A" }),
            Is.EqualTo(new[] { "--enable-features=WebMCP,A" }));
    }
}
