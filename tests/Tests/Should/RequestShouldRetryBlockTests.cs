using System.Diagnostics;
using Bromine.Playwright.Extensions.Assertions;
using Bromine.Playwright.Extensions.Configuration;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Should;

/// <summary>Retry blocks on <see cref="IAPIRequestContext"/>, backed by Playwright 1.66's <c>Expect(callback).ToPassAsync()</c>.</summary>
[TestFixture]
public class RequestShouldRetryBlockTests : ApiTestBase
{
    // Explicit, so a parallel test changing PlaywrightDefaults.ToPassTimeout can't shorten these.
    private static readonly TimeSpan Generous = TimeSpan.FromSeconds(10);

    // /api/eventually-ok answers 503 until it has been hit `failures` times under `key`.
    private static string EventuallyOk(int failures) => $"/api/eventually-ok?key={Guid.NewGuid():N}&failures={failures}";

    // ───────────────────────── AllPassAsync ─────────────────────────

    [Test]
    public async Task AllPassAsync_ShouldPass_OnceTheBlockStopsThrowing()
    {
        var url = EventuallyOk(failures: 2);
        var attempts = 0;

        await Request.Should().AllPassAsync(async r =>
        {
            attempts++;
            var response = await r.GetAsync(url);
            await response.Should().BeOKAsync().BodyContainsAsync("\"ready\":true");
        }, Generous);

        Assert.That(attempts, Is.EqualTo(3));
    }

    [Test]
    public void AllPassAsync_ShouldThrow_WithBecause_WhenTheBlockNeverPasses()
    {
        var url = EventuallyOk(failures: int.MaxValue);
        var timer = Stopwatch.StartNew();

        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () =>
        {
            await Request.Should().AllPassAsync(async r =>
            {
                var response = await r.GetAsync(url);
                await response.Should().BeOKAsync();
            }, TimeSpan.FromMilliseconds(800), because: "the service should come up");
        });

        Assert.That(ex!.Message, Does.Contain("the service should come up"));
        Assert.That(timer.ElapsedMilliseconds, Is.LessThan(5_000), "the block's timeout bounds the wait");
    }

    [Test]
    public async Task AllPassAsync_ShouldHonourIntervals()
    {
        var url = EventuallyOk(failures: 2);
        var timer = Stopwatch.StartNew();

        await Request.Should().AllPassAsync(async r =>
        {
            var response = await r.GetAsync(url);
            await response.Should().BeOKAsync();
        }, Generous, intervals: [TimeSpan.FromMilliseconds(400)]);

        // Two failed attempts, each followed by a 400ms pause.
        Assert.That(timer.ElapsedMilliseconds, Is.GreaterThanOrEqualTo(800));
    }

    [Test]
    public void Not_AllPassAsync_ShouldThrow_NotSupported()
    {
        Assert.Throws<NotSupportedException>(() => Request.Should().Not.AllPassAsync(_ => Task.CompletedTask));
    }

    [Test]
    public void AllPassAsync_ShouldRejectNegativeTimeout()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Request.Should().AllPassAsync(_ => Task.CompletedTask, TimeSpan.FromSeconds(-1)));
    }

    // ───────────────────────── EventuallyRespondAsync ─────────────────────────

    [Test]
    public async Task EventuallyRespondAsync_ShouldResend_UntilTheChainPasses()
    {
        var url = EventuallyOk(failures: 2);

        await Request.Should().EventuallyRespondAsync(
            r => r.GetAsync(url),
            res => res.Should().BeOKAsync().BodyContainsAsync("\"hits\":3"),
            Generous);
    }

    [Test]
    public async Task EventuallyRespondAsync_ShouldAcceptAnAsyncAssertion()
    {
        var url = EventuallyOk(failures: 1);

        await Request.Should().EventuallyRespondAsync(
            r => r.GetAsync(url),
            async res =>
            {
                await res.Should().BeOKAsync();
                Assert.That(res.Status, Is.EqualTo(200));
            },
            Generous);
    }

    [Test]
    public void EventuallyRespondAsync_ShouldThrow_WithTheLastFailure()
    {
        var url = EventuallyOk(failures: int.MaxValue);

        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () =>
        {
            await Request.Should().EventuallyRespondAsync(
                r => r.GetAsync(url),
                res => res.Should().HaveStatusAsync(200),
                TimeSpan.FromMilliseconds(600),
                because: "status should recover");
        });

        Assert.That(ex!.Message, Does.Contain("status should recover"));
        Assert.That(ex.Message, Does.Contain("got 503"));
    }

    [Test]
    public async Task EventuallyRespondAsync_ShouldChain_WithAllPassAsync()
    {
        var first = EventuallyOk(failures: 1);
        var second = EventuallyOk(failures: 1);

        await Request.Should()
            .EventuallyRespondAsync(r => r.GetAsync(first), res => res.Should().BeOKAsync(), Generous)
            .AllPassAsync(async r => await (await r.GetAsync(second)).Should().BeOKAsync(), Generous);
    }

    // ───────────────────────── PlaywrightDefaults.ToPassTimeout ─────────────────────────

    [Test]
    [NonParallelizable]
    public void ToPassTimeout_ShouldApply_WhenNoTimeoutIsPassed()
    {
        var url = EventuallyOk(failures: int.MaxValue);
        PlaywrightDefaults.ToPassTimeout = 500;
        try
        {
            var timer = Stopwatch.StartNew();
            Assert.ThrowsAsync<PlaywrightAssertionException>(async () =>
            {
                await Request.Should().EventuallyRespondAsync(r => r.GetAsync(url), res => res.Should().BeOKAsync());
            });
            Assert.That(timer.ElapsedMilliseconds, Is.LessThan(3_000), "30s Playwright default would have applied otherwise");
        }
        finally
        {
            PlaywrightDefaults.ToPassTimeout = 30_000;
        }
    }
}
