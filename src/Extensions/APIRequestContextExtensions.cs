using Microsoft.Playwright;

namespace Bromine.Playwright.Extensions.Extensions;

/// <summary>
/// Cookie and retry helpers for <see cref="IAPIRequestContext"/>; the cookie ones mirror the page-level ones in
/// <see cref="PageExtensions"/>. Built on the cookie API Playwright 1.64 added to request contexts.
/// <para>
/// A context's own <c>APIRequest</c> shares cookies with the browser context, so these also read
/// and change what the pages see; a standalone <c>playwright.APIRequest.NewContextAsync()</c>
/// keeps its own jar.
/// </para>
/// </summary>
public static class APIRequestContextExtensions
{
    /// <summary>
    /// Get a cookie by name, or <c>null</c> if there is none. Pass <paramref name="url"/> to
    /// consider only cookies that would be sent to it.
    /// </summary>
    public static async Task<BrowserContextCookiesResult?> GetCookieByNameAsync(
        this IAPIRequestContext request,
        string cookieName,
        string? url = null)
    {
        var cookies = url is null
            ? await request.CookiesAsync().ConfigureAwait(false)
            : await request.CookiesAsync(url).ConfigureAwait(false);
        return cookies.FirstOrDefault(c => string.Equals(c.Name, cookieName, StringComparison.Ordinal));
    }

    /// <summary>
    /// Set a cookie for <paramref name="url"/>: the domain is the URL's host and the path is the
    /// directory of its path (<c>/</c> for a bare origin). A request context has no current page,
    /// so unlike the page helper the URL is required. Without <paramref name="secure"/> the cookie is
    /// host-only and secure exactly when the URL is https; passing <paramref name="secure"/> sets it
    /// explicitly but makes the cookie a domain cookie, also sent to subdomains.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="url"/> is not an absolute http(s) URL.</exception>
    public static Task SetCookieAsync(
        this IAPIRequestContext request,
        string name,
        string value,
        string url,
        float? expires = null,
        bool? secure = null,
        bool? httpOnly = null,
        SameSiteAttribute? sameSite = null)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException($"Expected an absolute http(s) URL; got '{url}'.", nameof(url));

        // Url makes a host-only cookie but Playwright then derives Secure from the scheme, so an
        // explicit secure switches to Domain/Path (which also covers subdomains).
        var cookie = new Cookie
        {
            Name = name,
            Value = value,
            Expires = expires ?? -1,
            HttpOnly = httpOnly,
            SameSite = sameSite
        };
        if (secure is null)
        {
            cookie.Url = url;
        }
        else
        {
            var dir = uri.AbsolutePath[..(uri.AbsolutePath.LastIndexOf('/') + 1)];
            cookie.Domain = uri.Host;
            cookie.Path = dir.Length > 1 ? dir.TrimEnd('/') : "/";
            cookie.Secure = secure;
        }
        return request.AddCookiesAsync(new[] { cookie });
    }

    /// <summary>
    /// Remove every cookie named <paramref name="cookieName"/>, leaving the rest. To remove all
    /// cookies call <c>request.ClearCookiesAsync()</c> directly.
    /// </summary>
    public static Task ClearCookieAsync(this IAPIRequestContext request, string cookieName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cookieName);
        return request.ClearCookiesAsync(new APIRequestContextClearCookiesOptions { Name = cookieName });
    }

    /// <summary>Start a retry: <c>await request.Send(r => r.GetAsync(url)).Until(res => res.Should().BeOKAsync())</c> re-sends until the response passes and returns it. Nothing is sent until awaited.</summary>
    public static ResponseRetryBuilder Send(this IAPIRequestContext request, Func<IAPIRequestContext, Task<IAPIResponse>> send)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(send);
        return new ResponseRetryBuilder(request, send);
    }
}
