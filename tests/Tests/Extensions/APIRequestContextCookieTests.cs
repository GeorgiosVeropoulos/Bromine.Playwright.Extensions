using Bromine.Playwright.Extensions.Extensions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Extensions;

[TestFixture]
public class APIRequestContextCookieTests : ApiTestBase
{
    private static string BaseUrl => TestServerFixture.BaseUrl;

    [Test]
    public async Task SetCookieAsync_ThenGetCookieByNameAsync_ShouldRoundTrip()
    {
        await Request.SetCookieAsync("session", "abc", BaseUrl);

        var cookie = await Request.GetCookieByNameAsync("session");

        Assert.That(cookie, Is.Not.Null);
        Assert.That(cookie!.Value, Is.EqualTo("abc"));
        Assert.That(cookie.Domain, Is.EqualTo(new Uri(BaseUrl).Host));
        Assert.That(cookie.Path, Is.EqualTo("/"));
    }

    [Test]
    public async Task GetCookieByNameAsync_ShouldReturnNull_WhenMissing()
    {
        await Request.SetCookieAsync("other", "1", BaseUrl);

        Assert.That(await Request.GetCookieByNameAsync("session"), Is.Null);
    }

    [Test]
    public async Task GetCookieByNameAsync_ShouldBeCaseSensitive()
    {
        await Request.SetCookieAsync("Session", "abc", BaseUrl);

        Assert.That(await Request.GetCookieByNameAsync("session"), Is.Null);
    }

    [Test]
    public async Task GetCookieByNameAsync_WithUrl_ShouldIgnoreCookiesNotSentToIt()
    {
        await Request.SetCookieAsync("scoped", "1", BaseUrl);

        Assert.That(await Request.GetCookieByNameAsync("scoped", BaseUrl + "/api/ok"), Is.Not.Null);
        Assert.That(await Request.GetCookieByNameAsync("scoped", "http://other.test/"), Is.Null);
    }

    [Test]
    public async Task SetCookieAsync_ShouldApplyAttributes()
    {
        await Request.SetCookieAsync("flags", "1", BaseUrl, httpOnly: true, sameSite: SameSiteAttribute.Strict);

        var cookie = await Request.GetCookieByNameAsync("flags");

        Assert.That(cookie!.HttpOnly, Is.True);
        Assert.That(cookie.SameSite, Is.EqualTo(SameSiteAttribute.Strict));
        Assert.That(cookie.Expires, Is.EqualTo(-1));
    }

    [Test]
    public async Task ClearCookieAsync_ShouldRemoveOnlyTheNamedCookie()
    {
        await Request.SetCookieAsync("keep", "1", BaseUrl);
        await Request.SetCookieAsync("drop", "2", BaseUrl);

        await Request.ClearCookieAsync("drop");

        Assert.That(await Request.GetCookieByNameAsync("drop"), Is.Null);
        Assert.That(await Request.GetCookieByNameAsync("keep"), Is.Not.Null);
    }

    [Test]
    public async Task SetCookieAsync_ShouldDefaultSecure_FromTheScheme()
    {
        await Request.SetCookieAsync("plain", "1", BaseUrl);

        Assert.That((await Request.GetCookieByNameAsync("plain"))!.Secure, Is.False);
    }

    [Test]
    public async Task SetCookieAsync_ShouldHonourAnExplicitSecure_OnHttp()
    {
        await Request.SetCookieAsync("forced", "1", BaseUrl, secure: true);

        var cookie = await Request.GetCookieByNameAsync("forced");

        Assert.That(cookie!.Secure, Is.True);
        Assert.That(cookie.Domain, Is.EqualTo(new Uri(BaseUrl).Host));
        Assert.That(cookie.Path, Is.EqualTo("/"));
    }

    [Test]
    public async Task SetCookieAsync_WithExplicitSecure_ShouldUseTheUrlsDirectoryAsPath()
    {
        await Request.SetCookieAsync("scoped", "1", BaseUrl + "/api/users", secure: false);

        Assert.That((await Request.GetCookieByNameAsync("scoped"))!.Path, Is.EqualTo("/api"));
    }

    [TestCase(" ")]
    [TestCase("not a url")]
    [TestCase("ftp://example.com")]
    public void SetCookieAsync_ShouldReject_NonHttpUrls(string url)
    {
        Assert.ThrowsAsync<ArgumentException>(async () => await Request.SetCookieAsync("a", "1", url));
    }

    [Test]
    public void ClearCookieAsync_ShouldReject_BlankName()
    {
        Assert.ThrowsAsync<ArgumentException>(async () => await Request.ClearCookieAsync(""));
    }
}

/// <summary>A browser context's own APIRequest shares its cookie jar with the pages.</summary>
public class APIRequestContextSharedCookieTests : TestBase
{
    public APIRequestContextSharedCookieTests(BrowserType browser) : base(browser) { }

    [Test]
    public async Task ContextApiRequest_SetCookieAsync_ShouldBeVisibleToThePage()
    {
        await Context.APIRequest.SetCookieAsync("shared", "from-api", TestServerFixture.BaseUrl);

        var cookie = await Page.GetCookieByNameAsync("shared");

        Assert.That(cookie?.Value, Is.EqualTo("from-api"));
    }

    [Test]
    public async Task ContextApiRequest_ClearCookieAsync_ShouldRemoveItFromThePage()
    {
        await Page.SetCookieAsync("shared", "from-page");

        await Context.APIRequest.ClearCookieAsync("shared");

        Assert.That(await Page.GetCookieByNameAsync("shared"), Is.Null);
    }
}
