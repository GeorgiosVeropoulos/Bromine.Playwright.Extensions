using Bromine.Playwright.Extensions.Assertions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Should;

public class LocatorShouldCountTests : TestBase
{
    public LocatorShouldCountTests(BrowserType browser) : base(browser) { }

    private ILocator Items => Page.Locator("li");

    [SetUp]
    public async Task ThreeItems()
    {
        await Page.SetContentAsync("<ul><li>a</li><li>b</li><li>c</li></ul>");
    }

    private Task AddItemsLaterAsync(int count, int delayMs = 400) =>
        Page.EvaluateAsync(
            "([n, d]) => setTimeout(() => { for (let i = 0; i < n; i++) document.querySelector('ul').append(document.createElement('li')); }, d)",
            new[] { count, delayMs });

    private Task RemoveItemsLaterAsync(int count, int delayMs = 400) =>
        Page.EvaluateAsync(
            "([n, d]) => setTimeout(() => { for (let i = 0; i < n; i++) document.querySelector('li')?.remove(); }, d)",
            new[] { count, delayMs });

    // ───────────────────────── GreaterThan ─────────────────────────

    [Test]
    public async Task HaveCountGreaterThanAsync_ShouldPass_WhenCountIsAbove()
    {
        await Items.Should().HaveCountGreaterThanAsync(2);
    }

    [Test]
    public void HaveCountGreaterThanAsync_ShouldThrow_WhenCountIsEqual()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await Items.Should().HaveCountGreaterThanAsync(3));

        Assert.That(ex!.Message, Does.Contain("to have count greater than 3, but found 3"));
    }

    [Test]
    public async Task HaveCountGreaterThanAsync_ShouldPoll_UntilElementsAppear()
    {
        await AddItemsLaterAsync(2);

        await Items.Should().HaveCountGreaterThanAsync(4);
    }

    [Test]
    public async Task HaveCountGreaterThanAsync_Not_ShouldPass_WhenCountIsEqual()
    {
        await Items.Should().Not.HaveCountGreaterThanAsync(3);
    }

    [Test]
    public void HaveCountGreaterThanAsync_Not_ShouldThrow_WhenCountIsAbove()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await Items.Should().Not.HaveCountGreaterThanAsync(1));

        Assert.That(ex!.Message, Does.Contain("not to have count greater than 1, but found 3"));
    }

    [Test]
    public async Task HaveCountGreaterThanAsync_Not_ShouldPoll_UntilElementsDisappear()
    {
        await RemoveItemsLaterAsync(2);

        await Items.Should().Not.HaveCountGreaterThanAsync(1);
    }

    [Test]
    public async Task HaveCountGreaterThanAsync_ShouldPass_ForZero_WhenAnyMatch()
    {
        await Items.Should().HaveCountGreaterThanAsync(0);
    }

    [Test]
    public void HaveCountGreaterThanAsync_ShouldThrow_WhenNothingMatches()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Page.Locator(".missing").Should().HaveCountGreaterThanAsync(0));

        Assert.That(ex!.Message, Does.Contain("but found 0"));
    }

    // ───────────────────────── GreaterThanOrEqualTo ─────────────────────────

    [Test]
    public async Task HaveCountGreaterThanOrEqualToAsync_ShouldPass_WhenCountIsEqual()
    {
        await Items.Should().HaveCountGreaterThanOrEqualToAsync(3);
    }

    [Test]
    public void HaveCountGreaterThanOrEqualToAsync_ShouldThrow_WhenCountIsBelow()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await Items.Should().HaveCountGreaterThanOrEqualToAsync(4));

        Assert.That(ex!.Message, Does.Contain("to have count greater than or equal to 4, but found 3"));
    }

    [Test]
    public async Task HaveCountGreaterThanOrEqualToAsync_Not_ShouldPass_WhenCountIsBelow()
    {
        await Items.Should().Not.HaveCountGreaterThanOrEqualToAsync(4);
    }

    // ───────────────────────── LessThan ─────────────────────────

    [Test]
    public async Task HaveCountLessThanAsync_ShouldPass_WhenCountIsBelow()
    {
        await Items.Should().HaveCountLessThanAsync(4);
    }

    [Test]
    public void HaveCountLessThanAsync_ShouldThrow_WhenCountIsEqual()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await Items.Should().HaveCountLessThanAsync(3));

        Assert.That(ex!.Message, Does.Contain("to have count less than 3, but found 3"));
    }

    [Test]
    public async Task HaveCountLessThanAsync_ShouldPoll_UntilElementsDisappear()
    {
        await RemoveItemsLaterAsync(2);

        await Items.Should().HaveCountLessThanAsync(2);
    }

    [Test]
    public async Task HaveCountLessThanAsync_Not_ShouldPass_WhenCountIsEqual()
    {
        await Items.Should().Not.HaveCountLessThanAsync(3);
    }

    // ───────────────────────── LessThanOrEqualTo ─────────────────────────

    [Test]
    public async Task HaveCountLessThanOrEqualToAsync_ShouldPass_WhenCountIsEqual()
    {
        await Items.Should().HaveCountLessThanOrEqualToAsync(3);
    }

    [Test]
    public async Task HaveCountLessThanOrEqualToAsync_ShouldPass_WhenNothingMatches()
    {
        await Page.Locator(".missing").Should().HaveCountLessThanOrEqualToAsync(0);
    }

    [Test]
    public void HaveCountLessThanOrEqualToAsync_ShouldThrow_WhenCountIsAbove()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await Items.Should().HaveCountLessThanOrEqualToAsync(2));

        Assert.That(ex!.Message, Does.Contain("to have count less than or equal to 2, but found 3"));
    }

    [Test]
    public async Task HaveCountLessThanOrEqualToAsync_Not_ShouldPass_WhenCountIsAbove()
    {
        await Items.Should().Not.HaveCountLessThanOrEqualToAsync(2);
    }

    // ───────────────────────── Between ─────────────────────────

    [TestCase(1, 3)]
    [TestCase(3, 3)]
    [TestCase(3, 10)]
    public async Task HaveCountBetweenAsync_ShouldPass_WhenCountIsInsideInclusiveRange(int min, int max)
    {
        await Items.Should().HaveCountBetweenAsync(min, max);
    }

    [TestCase(4, 6)]
    [TestCase(0, 2)]
    public void HaveCountBetweenAsync_ShouldThrow_WhenCountIsOutsideRange(int min, int max)
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await Items.Should().HaveCountBetweenAsync(min, max));

        Assert.That(ex!.Message, Does.Contain($"to have count between {min} and {max}, but found 3"));
    }

    [Test]
    public async Task HaveCountBetweenAsync_ShouldPoll_UntilCountEntersRange()
    {
        await AddItemsLaterAsync(3);

        await Items.Should().HaveCountBetweenAsync(5, 7);
    }

    [Test]
    public async Task HaveCountBetweenAsync_Not_ShouldPass_WhenCountIsOutsideRange()
    {
        await Items.Should().Not.HaveCountBetweenAsync(4, 6);
    }

    [Test]
    public void HaveCountBetweenAsync_Not_ShouldThrow_WhenCountIsInsideRange()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await Items.Should().Not.HaveCountBetweenAsync(2, 4));

        Assert.That(ex!.Message, Does.Contain("not to have count between 2 and 4, but found 3"));
    }

    // ───────────────────────── Argument validation ─────────────────────────

    [Test]
    public void CountAssertions_ShouldRejectNegativeCounts_AtCallTime()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Items.Should().HaveCountGreaterThanAsync(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Items.Should().HaveCountGreaterThanOrEqualToAsync(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Items.Should().HaveCountLessThanAsync(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Items.Should().HaveCountLessThanOrEqualToAsync(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Items.Should().HaveCountBetweenAsync(-1, 2));
        });
    }

    [Test]
    public void Not_ShouldNotLeak_AfterArgumentValidationThrows()
    {
        // Reusing one builder is the point: it proves Not doesn't leak past a throwing call.
#pragma warning disable BROW201
        var should = Items.Should();
#pragma warning restore BROW201

        Assert.Throws<ArgumentOutOfRangeException>(() => should.Not.HaveCountGreaterThanAsync(-1));

        Assert.DoesNotThrowAsync(async () => await should.HaveCountGreaterThanAsync(2));
    }

    [Test]
    public void HaveCountBetweenAsync_ShouldReject_MaxBelowMin()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Items.Should().HaveCountBetweenAsync(5, 2));
    }

    // ───────────────────────── Chaining / because ─────────────────────────

    [Test]
    public async Task CountAssertions_ShouldChain()
    {
        await Items.Should()
            .HaveCountGreaterThanAsync(1)
            .HaveCountLessThanAsync(5)
            .Not.HaveCountBetweenAsync(10, 20);
    }

    [Test]
    public void CountAssertions_ShouldIncludeBecause_InFailure()
    {
        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(
            async () => await Items.Should().HaveCountGreaterThanAsync(5, "the list should have loaded {0} items", 6));

        Assert.That(ex!.Message, Does.StartWith("the list should have loaded 6 items"));
    }

    // ───────────────────────── HaveVisibleCountAsync (Playwright 1.63) ─────────────────────────

    private async Task MixedVisibilityAsync() =>
        await Page.SetContentAsync("<ul><li>a</li><li style='display:none'>b</li><li>c</li><li hidden>d</li></ul>");

    [Test]
    public async Task HaveVisibleCountAsync_ShouldIgnoreHiddenMatches()
    {
        await MixedVisibilityAsync();

        await Items.Should().HaveCountAsync(4).HaveVisibleCountAsync(2);
    }

    [Test]
    public async Task HaveVisibleCountAsync_ShouldThrow_WhenVisibleCountDiffers()
    {
        await MixedVisibilityAsync();

        Assert.ThrowsAsync<PlaywrightAssertionException>(async () => await Items.Should().HaveVisibleCountAsync(4,
            new LocatorAssertionsToHaveCountOptions { Timeout = 300 }));
    }

    [Test]
    public async Task HaveVisibleCountAsync_ShouldPoll_UntilAnElementBecomesVisible()
    {
        await MixedVisibilityAsync();
        await Page.EvaluateAsync("setTimeout(() => document.querySelector('[hidden]').hidden = false, 400)");

        await Items.Should().HaveVisibleCountAsync(3);
    }

    [Test]
    public async Task HaveVisibleCountAsync_Not_ShouldPass_WhenVisibleCountDiffers()
    {
        await MixedVisibilityAsync();

        await Items.Should().Not.HaveVisibleCountAsync(4);
    }

    [Test]
    public async Task HaveVisibleCountAsync_ShouldPass_ForZero_WhenAllMatchesAreHidden()
    {
        await Page.SetContentAsync("<ul><li hidden>a</li><li style='display:none'>b</li></ul>");

        await Items.Should().HaveVisibleCountAsync(0);
    }

    [Test]
    public void HaveVisibleCountAsync_ShouldReject_NegativeCount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Items.Should().HaveVisibleCountAsync(-1));
    }

    [Test]
    public async Task VisibleLocator_ShouldCompose_WithCountComparisons()
    {
        await MixedVisibilityAsync();

        await Items.Visible.Should().HaveCountGreaterThanAsync(1).HaveCountLessThanAsync(3);
    }
}
