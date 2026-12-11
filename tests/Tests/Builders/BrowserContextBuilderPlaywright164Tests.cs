using Bromine.Playwright.Extensions.Builders;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Builders;

#nullable disable

/// <summary>Builder options backed by Playwright 1.64 APIs: video frame rate.</summary>
[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
[Parallelizable(ParallelScope.Children)]
public class BrowserContextBuilderPlaywright164Tests
{
    private IPlaywright _playwright;
    private IBrowser _browser;
    private IBrowserContext _context;
    private string _tempDir;

    [SetUp]
    public async Task SetUp()
    {
        _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        _tempDir = Path.Combine(Path.GetTempPath(), $"pw-164-{Guid.NewGuid()}");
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

    private async Task<long> RecordVideoBytesAsync(int fps)
    {
        var dir = Path.Combine(_tempDir, $"fps-{fps}");
        _context = await BrowserContextBuilder.For(_browser).WithVideoRecording(dir).WithVideoFps(fps).BuildAsync();
        var page = await _context.NewPageAsync();
        await page.SetContentAsync("<div id='d'>0</div><script>let i = 0; setInterval(() => d.textContent = ++i, 10)</script>");
        await Task.Delay(1_500);
        await _context.CloseAsync();
        _context = null;
        return new FileInfo(Directory.GetFiles(dir).Single()).Length;
    }

    [Test]
    public async Task WithVideoFps_HigherRate_ShouldRecordMoreFrames()
    {
        var low = await RecordVideoBytesAsync(5);
        var high = await RecordVideoBytesAsync(50);

        // Loose on purpose: file size under parallel load is noisy; 10x the frames still clearly wins.
        Assert.That(high, Is.GreaterThan(low), $"5 fps: {low} bytes, 50 fps: {high} bytes");
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void WithVideoFps_ShouldReject_NonPositiveRates(int fps)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BrowserContextBuilder.For(_browser).WithVideoFps(fps));
    }

    [Test]
    public void WithVideoFps_WithoutVideoRecording_ShouldThrowOnBuild()
    {
        var ex = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await BrowserContextBuilder.For(_browser).WithVideoFps(30).BuildAsync());

        Assert.That(ex!.Message, Does.Contain("WithVideoRecording"));
    }

    [Test]
    public void WithVideoFps_ShouldReturnSameBuilder()
    {
        var builder = BrowserContextBuilder.For(_browser);

        Assert.That(builder.WithVideoFps(30), Is.SameAs(builder));
    }
}
