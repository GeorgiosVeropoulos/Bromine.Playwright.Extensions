using System.Diagnostics;
using Bromine.Playwright.Extensions.Assertions;
using Bromine.Playwright.Extensions.Configuration;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Should;

public class LocatorShouldSatisfyTests : TestBase
{
    public LocatorShouldSatisfyTests(BrowserType browser) : base(browser) { }

    private ILocator Box => Page.Locator("#box");

    [SetUp]
    public async Task Box200Wide()
    {
        await Page.SetContentAsync("<div id='box' style='width:200px' data-state='idle'>box</div><p>a</p><p>b</p>");
    }

    private Task SetStateLaterAsync(string state, int delayMs = 400) =>
        Page.EvaluateAsync(
            "([s, d]) => setTimeout(() => document.getElementById('box').dataset.state = s, d)",
            new object[] { state, delayMs });

    [Test]
    public async Task SatisfyAsync_ShouldPass_WhenPredicateIsTruthy()
    {
        await Box.Should().SatisfyAsync("el => el.offsetWidth === 200");
    }

    [Test]
    public async Task SatisfyAsync_ShouldPoll_UntilPredicateBecomesTruthy()
    {
        await SetStateLaterAsync("ready");

        await Box.Should().SatisfyAsync("el => el.dataset.state === 'ready'");
    }

    [Test]
    public async Task SatisfyAsync_WithArg_ShouldPassArgumentToPredicate()
    {
        await Box.Should().SatisfyAsync("(el, w) => el.offsetWidth >= w", 150, null);
    }

    [Test]
    public void SatisfyAsync_WithArg_ShouldThrow_WhenPredicateIsFalsy()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Box.Should().SatisfyAsync("(el, w) => el.offsetWidth >= w", 500, new() { Timeout = 300 }));

        Assert.That(ex!.Message, Does.Contain("to satisfy `(el, w) => el.offsetWidth >= w`"));
    }

    [Test]
    public void SatisfyAsync_ShouldThrow_WithPredicateInMessage_WhenNeverTruthy()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Box.Should().SatisfyAsync("el => el.dataset.state === 'ready'"));

        Assert.That(ex!.Message, Does.Contain("to satisfy `el => el.dataset.state === 'ready'`, but it still did not"));
    }

    [Test]
    public void SatisfyAsync_ShouldDefaultToAssertionTimeout()
    {
        var stopwatch = Stopwatch.StartNew();

        Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await Box.Should().SatisfyAsync("el => false"));

        Assert.That(stopwatch.ElapsedMilliseconds, Is.GreaterThanOrEqualTo(PlaywrightDefaults.AssertionTimeout * 0.9));
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(PlaywrightDefaults.AssertionTimeout * 3));
    }

    [Test]
    public void SatisfyAsync_ShouldHonourExplicitTimeout()
    {
        var stopwatch = Stopwatch.StartNew();

        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Box.Should().SatisfyAsync("el => false", new LocatorWaitForFunctionOptions { Timeout = 300 }));

        Assert.That(ex!.Message, Does.Contain("after 300ms"));
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(PlaywrightDefaults.AssertionTimeout));
    }

    [Test]
    public async Task SatisfyAsync_Not_ShouldPass_WhenPredicateIsFalsy()
    {
        await Box.Should().Not.SatisfyAsync("el => el.dataset.state === 'ready'");
    }

    [Test]
    public async Task SatisfyAsync_Not_ShouldPoll_UntilPredicateBecomesFalsy()
    {
        await SetStateLaterAsync("busy");

        await Box.Should().Not.SatisfyAsync("el => el.dataset.state === 'idle'");
    }

    [Test]
    public async Task SatisfyAsync_Not_WithArg_ShouldPass_WhenPredicateIsFalsy()
    {
        await Box.Should().Not.SatisfyAsync("(el, w) => el.offsetWidth > w", 500, null);
    }

    [TestCase("async el => false")]
    [TestCase("el => Promise.resolve(false)")]
    public void SatisfyAsync_ShouldRejectAsyncPredicate_InsteadOfPassingOnAPromise(string predicate)
    {
        var stopwatch = Stopwatch.StartNew();

        var ex = Assert.ThrowsAsync<PlaywrightException>(async () => await Box.Should().SatisfyAsync(predicate));

        Assert.That(ex!.Message, Does.Contain("must be synchronous"));
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(PlaywrightDefaults.AssertionTimeout / 2));
    }

    [Test]
    public void SatisfyAsync_Not_ShouldRejectAsyncPredicate()
    {
        var ex = Assert.ThrowsAsync<PlaywrightException>(async () => await Box.Should().Not.SatisfyAsync("async el => true"));

        Assert.That(ex!.Message, Does.Contain("must be synchronous"));
    }

    [Test]
    public async Task SatisfyAsync_ShouldSupportPlainExpression_InBothDirections()
    {
        await Box.Should()
            .SatisfyAsync("document.readyState === 'complete'")
            .Not.SatisfyAsync("document.title === 'no such title'");
    }

    [Test]
    public async Task SatisfyAsync_ShouldTolerateTrailingLineComment_InBothDirections()
    {
        await Box.Should()
            .SatisfyAsync("el => el.offsetWidth === 200 // fixed width")
            .Not.SatisfyAsync("el => el.offsetWidth === 0 // never collapsed");
    }

    [Test]
    public void Not_ShouldNotLeak_AfterArgumentValidationThrows()
    {
        // Reusing one builder is the point: it proves Not doesn't leak past a throwing call.
#pragma warning disable BROW201
        var should = Box.Should();
#pragma warning restore BROW201

        Assert.Throws<ArgumentException>(() => should.Not.SatisfyAsync(" "));

        Assert.DoesNotThrowAsync(async () => await should.SatisfyAsync("el => el.offsetWidth === 200"));
    }

    [Test]
    public void SatisfyAsync_Not_ShouldThrow_WhenPredicateStaysTruthy()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Box.Should().Not.SatisfyAsync("el => true", new LocatorWaitForFunctionOptions { Timeout = 300 }));

        Assert.That(ex!.Message, Does.Contain("not to satisfy `el => true`, but it still did"));
    }

    [Test]
    public void SatisfyAsync_ShouldFailFast_WhenPredicateThrows()
    {
        var stopwatch = Stopwatch.StartNew();

        var ex = Assert.ThrowsAsync<PlaywrightException>(
            async () => await Box.Should().SatisfyAsync("el => { throw new Error('boom') }"));

        Assert.That(ex!.Message, Does.Contain("boom"));
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(PlaywrightDefaults.AssertionTimeout / 2));
    }

    [Test]
    public void SatisfyAsync_ShouldFail_OnStrictModeViolation()
    {
        var ex = Assert.ThrowsAsync<PlaywrightException>(
            async () => await Page.Locator("p").Should().SatisfyAsync("el => true"));

        Assert.That(ex!.Message, Does.Contain("strict mode violation"));
    }

    [Test]
    public void SatisfyAsync_ShouldTimeOut_WhenLocatorMatchesNothing()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Page.Locator("#missing").Should().SatisfyAsync("el => true", new LocatorWaitForFunctionOptions { Timeout = 300 }));

        Assert.That(ex!.Message, Does.Contain("but it still did not after 300ms"));
    }

    [Test]
    public void SatisfyAsync_ShouldReject_BlankPredicate_AtCallTime()
    {
        Assert.Throws<ArgumentException>(() => Box.Should().SatisfyAsync(" "));
    }

    [Test]
    public void SatisfyAsync_ShouldIncludeBecause_InFailure()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Box.Should().SatisfyAsync("el => false", new LocatorWaitForFunctionOptions { Timeout = 200 }, "the box should {0}", "grow"));

        Assert.That(ex!.Message, Does.StartWith("the box should grow"));
    }

    [Test]
    public async Task SatisfyAsync_ShouldChain_WithOtherAssertions()
    {
        await Box.Should()
            .BeVisibleAsync()
            .SatisfyAsync("el => el.offsetWidth === 200")
            .Not.SatisfyAsync("el => el.offsetWidth === 0");
    }
}
