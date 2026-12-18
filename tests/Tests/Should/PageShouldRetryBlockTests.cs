using Bromine.Playwright.Extensions.Assertions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Should;

/// <summary>Retry blocks on <see cref="IPage"/> and <see cref="ILocator"/>, backed by Playwright 1.66's <c>Expect(callback).ToPassAsync()</c>.</summary>
public class PageShouldRetryBlockTests(BrowserType browser) : TestBase(browser)
{
    private static readonly TimeSpan Generous = TimeSpan.FromSeconds(10);

    // Short inner timeout, so each failed attempt fails fast and the block retries.
    private static readonly LocatorAssertionsToHaveTextOptions Quick = new() { Timeout = 100 };

    [Test]
    public async Task Page_AllPassAsync_ShouldRedoTheAction_UntilTheAssertionPasses()
    {
        var attempts = 0;

        await Page.Should().AllPassAsync(async p =>
        {
            attempts++;
            await p.GetByTestId("counter-btn").ClickAsync();
            await p.GetByTestId("counter-value").Should().HaveTextAsync("3", Quick);
        }, Generous);

        Assert.That(attempts, Is.EqualTo(3));
    }

    [Test]
    public async Task Page_AllPassAsync_ShouldChain_WithOtherAssertions()
    {
        await Page.Should()
            .HaveTitleAsync(new System.Text.RegularExpressions.Regex("."))
            .AllPassAsync(async p => await p.GetByTestId("heading").Should().BeVisibleAsync(), Generous)
            .Not.HavePageErrorsAsync();
    }

    [Test]
    public void Page_AllPassAsync_ShouldThrow_WithBecause_WhenTheBlockNeverPasses()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () =>
        {
            await Page.Should().AllPassAsync(
                async p => await p.GetByTestId("counter-value").Should().HaveTextAsync("never", Quick),
                TimeSpan.FromMilliseconds(600), null, "the counter should reach {0}", "never");
        });

        Assert.That(ex!.Message, Does.Contain("the counter should reach never"));
    }

    [Test]
    public async Task Locator_AllPassAsync_ShouldPassTheLocator_IntoTheBlock()
    {
        var value = Page.GetByTestId("counter-value");

        await value.Should().AllPassAsync(async l =>
        {
            await Page.GetByTestId("counter-btn").ClickAsync();
            await l.Should().HaveTextAsync("2", Quick);
        }, Generous);
    }

    [Test]
    public void Not_AllPassAsync_ShouldThrow_NotSupported()
    {
        Assert.Throws<NotSupportedException>(() => Page.Should().Not.AllPassAsync(_ => Task.CompletedTask));
        Assert.Throws<NotSupportedException>(() => Page.GetByTestId("heading").Should().Not.AllPassAsync(_ => Task.CompletedTask));
    }
}
