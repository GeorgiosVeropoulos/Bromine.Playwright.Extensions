using Bromine.Playwright.Extensions.Assertions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Exceptions;

/// <summary>
/// The exception type follows Playwright (1.65+): assertion failures are PlaywrightAssertionException,
/// other failures PlaywrightException; a `because` message is prepended without changing the type.
/// </summary>
public class AssertionExceptionTypeTests : TestBase
{
    public AssertionExceptionTypeTests(BrowserType browser) : base(browser) { }

    [SetUp]
    public async Task Content()
    {
        await Page.SetContentAsync("<button disabled>b</button><p>a</p><p>b</p>");
    }

    [Test]
    public void WrappedAssertion_WithoutBecause_ShouldThrowPlaywrightsAssertionException()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Page.Locator("button").Should().BeEnabledAsync(new() { Timeout = 300 }));

        // No because: Playwright's own exception propagates unwrapped.
        Assert.That(ex!.InnerException, Is.Null);
    }

    [Test]
    public void WrappedAssertion_WithBecause_ShouldKeepTheAssertionType_AndPrependTheReason()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Page.Locator("button").Should().BeEnabledAsync(new() { Timeout = 300 }, "the {0} must be clickable", "save button"));

        Assert.That(ex!.Message, Does.StartWith("the save button must be clickable\n"));
        Assert.That(ex.InnerException, Is.InstanceOf<PlaywrightAssertionException>());
    }

    [Test]
    public void CustomAssertion_ShouldThrowAssertionException_WithAndWithoutBecause()
    {
        Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Page.Locator("p").Should().HaveCountGreaterThanAsync(5));

        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Page.Locator("p").Should().HaveCountGreaterThanAsync(5, "the list should load"));

        Assert.That(ex!.Message, Does.StartWith("the list should load\n"));
    }

    [Test]
    public void NonAssertionFailure_WithBecause_ShouldStayPlaywrightException_AndPrependTheReason()
    {
        // SatisfyAsync runs through WaitForFunctionAsync, where strict mode is a usage error.
        var ex = Assert.ThrowsAsync<PlaywrightException>(
            async () => await Page.Locator("p").Should().SatisfyAsync("el => true", null, "only one paragraph is expected"));

        Assert.That(ex!.Message, Does.StartWith("only one paragraph is expected\n"));
        Assert.That(ex.Message, Does.Contain("strict mode violation"));
    }

    [Test]
    public void AssertionException_ShouldStillBeCaughtAsPlaywrightException()
    {
        Assert.CatchAsync<PlaywrightException>(
            async () => await Page.Locator("button").Should().BeEnabledAsync(new() { Timeout = 300 }, "because"));
    }

    [Test]
    public void WrappedAssertion_StrictModeViolation_FollowsPlaywright_AsAnAssertionFailure()
    {
        // Inside Expect, Playwright reports strict mode as a failed assertion, and we follow it.
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Page.Locator("p").Should().BeVisibleAsync(new() { Timeout = 300 }));

        Assert.That(ex!.Message, Does.Contain("strict mode violation"));
    }

    [Test]
    public async Task WebMcpAssertion_OnAClosedPage_ShouldFailFast_AsPlaywrightException()
    {
        var page = await Context.NewPageAsync();
        await page.CloseAsync();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        var ex = Assert.CatchAsync<PlaywrightException>(async () => await page.Should().HaveWebMcpToolAsync("search"));

        Assert.That(ex, Is.Not.InstanceOf<PlaywrightAssertionException>());
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(Bromine.Playwright.Extensions.Configuration.PlaywrightDefaults.AssertionTimeout / 2));
    }
}
