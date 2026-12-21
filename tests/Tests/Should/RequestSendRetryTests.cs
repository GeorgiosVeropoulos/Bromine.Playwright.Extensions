using System.Diagnostics;
using Bromine.Playwright.Extensions.Assertions;
using Bromine.Playwright.Extensions.Extensions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Should;

// Two tests assign the builder on purpose, to test await-once and validation.
#pragma warning disable BROW201

/// <summary>Covers the <c>request.Send(…).Until(…)</c> retry builder, which returns the response that passed.</summary>
[TestFixture]
public class RequestSendRetryTests : ApiTestBase
{
    private static readonly TimeSpan Generous = TimeSpan.FromSeconds(10);

    private static string EventuallyOk(int failures) => $"/api/eventually-ok?key={Guid.NewGuid():N}&failures={failures}";

    [Test]
    public async Task Until_ShouldReturnThePassingResponse_WithItsBodyReadable()
    {
        var url = EventuallyOk(failures: 2);

        var response = await Request
            .Send(r => r.GetAsync(url))
            .Until(res => res.Should().BeOKAsync())
            .Within(Generous);

        Assert.That(response.Status, Is.EqualTo(200));
        var body = await response.JsonAsync();
        Assert.That(body!.Value.GetProperty("hits").GetInt32(), Is.EqualTo(3), "the third attempt is the one that passed");
    }

    [Test]
    public async Task Until_ShouldUseDefaults_WhenNotConfigured()
    {
        var url = EventuallyOk(failures: 1);

        var response = await Request
            .Send(r => r.GetAsync(url))
            .Until(res => res.Should().BeOKAsync());

        Assert.That(response.Ok, Is.True);
    }

    [Test]
    public async Task Until_ShouldAcceptAnAsyncAssertion()
    {
        var url = EventuallyOk(failures: 1);

        var response = await Request
            .Send(r => r.GetAsync(url))
            .Until(async res =>
            {
                await res.Should().BeOKAsync();
                Assert.That(await res.TextAsync(), Does.Contain("\"ready\":true"));
            })
            .Within(Generous);

        Assert.That(await response.TextAsync(), Does.Contain("\"ready\":true"));
    }

    [Test]
    public void Within_ShouldBoundTheWait_AndThrowTheLastFailure()
    {
        var url = EventuallyOk(failures: int.MaxValue);
        var timer = Stopwatch.StartNew();

        var ex = Assert.ThrowsAsync<PlaywrightAssertionException>(async () =>
            await Request
                .Send(r => r.GetAsync(url))
                .Until(res => res.Should().HaveStatusAsync(200))
                .Within(TimeSpan.FromMilliseconds(600)));

        Assert.That(ex!.Message, Does.Contain("got 503"));
        Assert.That(timer.ElapsedMilliseconds, Is.LessThan(5_000));
    }

    [Test]
    public async Task Every_ShouldSetTheDelayBetweenAttempts()
    {
        var url = EventuallyOk(failures: 2);
        var timer = Stopwatch.StartNew();

        await Request
            .Send(r => r.GetAsync(url))
            .Until(res => res.Should().BeOKAsync())
            .Within(Generous)
            .Every(TimeSpan.FromMilliseconds(400));

        // Two failed attempts, each followed by a 400ms pause.
        Assert.That(timer.ElapsedMilliseconds, Is.GreaterThanOrEqualTo(800));
    }

    [Test]
    public void Until_ShouldDisposeFailedResponses()
    {
        var url = EventuallyOk(failures: int.MaxValue);
        var seen = new List<IAPIResponse>();

        Assert.ThrowsAsync<PlaywrightAssertionException>(async () =>
            await Request
                .Send(async r => { var res = await r.GetAsync(url); seen.Add(res); return res; })
                .Until(res => res.Should().BeOKAsync())
                .Within(TimeSpan.FromMilliseconds(500)));

        Assert.That(seen, Is.Not.Empty);
        foreach (var res in seen)
            Assert.CatchAsync<PlaywrightException>(async () => await res.BodyAsync(), "a failed attempt's body should have been disposed");
    }

    [Test]
    public async Task Awaiting_ShouldSendNothing_UntilAwaited_AndOnlyOnce()
    {
        var sends = 0;
        var retry = Request
            .Send(r => { sends++; return r.GetAsync("/api/ok"); })
            .Until(res => res.Should().BeOKAsync());

        Assert.That(sends, Is.Zero, "building the retry should not send");

        var first = await retry;
        var second = await retry;

        Assert.That(sends, Is.EqualTo(1));
        Assert.That(second, Is.SameAs(first));
        Assert.Throws<InvalidOperationException>(() => retry.Within(Generous), "configuring after the first await has no effect, so it should throw");
    }

    [Test]
    public void Builder_ShouldValidateArguments_WhenConfigured()
    {
        Assert.Throws<ArgumentNullException>(() => Request.Send(null!));
        Assert.Throws<ArgumentNullException>(() => Request.Send(r => r.GetAsync("/api/ok")).Until((Func<IAPIResponse, Task>)null!));

        var retry = Request.Send(r => r.GetAsync("/api/ok")).Until(res => res.Should().BeOKAsync());
        Assert.Throws<ArgumentOutOfRangeException>(() => retry.Within(TimeSpan.FromSeconds(-1)));
        Assert.Throws<ArgumentException>(() => retry.Every());
        Assert.Throws<ArgumentOutOfRangeException>(() => retry.Every(TimeSpan.FromMilliseconds(-5)));
    }
}
