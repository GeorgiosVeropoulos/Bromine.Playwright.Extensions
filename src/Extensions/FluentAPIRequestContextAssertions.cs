using Bromine.Playwright.Extensions.Reason;
using Microsoft.Playwright;

namespace Bromine.Playwright.Extensions.Extensions;

/// <summary>Retry blocks on an <see cref="IAPIRequestContext"/>; they live here, not on the response, because a response never changes and must be re-sent.</summary>
public class FluentAPIRequestContextAssertions : FluentBase<FluentAPIRequestContextAssertions>
{
    private readonly IAPIRequestContext _request;

    public FluentAPIRequestContextAssertions(IAPIRequestContext request, bool negateNext = false)
    {
        _request = request;
        NegateNext = negateNext;
    }

    /// <summary>Re-run <paramref name="block"/> (send requests inside it) until it passes or <paramref name="timeout"/> elapses; cannot be negated. Playwright 1.66+.</summary>
    public FluentAPIRequestContextAssertions AllPassAsync(
        Func<IAPIRequestContext, Task> block,
        TimeSpan? timeout = null,
        IEnumerable<TimeSpan>? intervals = null,
        string because = "", params object[] becauseArgs)
    {
        ArgumentNullException.ThrowIfNull(block);
        AddRetryBlockStep(() => block(_request), timeout, intervals, new Because(because, becauseArgs));
        return this;
    }

    /// <summary>Re-send <paramref name="send"/> until its response passes the <paramref name="assert"/> chain; each response is disposed after its check. Playwright 1.66+.</summary>
    public FluentAPIRequestContextAssertions EventuallyRespondAsync(
        Func<IAPIRequestContext, Task<IAPIResponse>> send,
        Func<IAPIResponse, FluentAPIResponseAssertions> assert,
        TimeSpan? timeout = null,
        IEnumerable<TimeSpan>? intervals = null,
        string because = "", params object[] becauseArgs)
    {
        ArgumentNullException.ThrowIfNull(assert);
        return EventuallyRespondAsync(send, async response => await assert(response), timeout, intervals, because, becauseArgs);
    }

    /// <summary>Re-send <paramref name="send"/> until <paramref name="assert"/> completes without throwing; each response is disposed after its check. Playwright 1.66+.</summary>
    public FluentAPIRequestContextAssertions EventuallyRespondAsync(
        Func<IAPIRequestContext, Task<IAPIResponse>> send,
        Func<IAPIResponse, Task> assert,
        TimeSpan? timeout = null,
        IEnumerable<TimeSpan>? intervals = null,
        string because = "", params object[] becauseArgs)
    {
        ArgumentNullException.ThrowIfNull(send);
        ArgumentNullException.ThrowIfNull(assert);
        AddRetryBlockStep(async () =>
        {
            var response = await send(_request).ConfigureAwait(false);
            try
            {
                await assert(response).ConfigureAwait(false);
            }
            finally
            {
                await response.DisposeAsync().ConfigureAwait(false);
            }
        }, timeout, intervals, new Because(because, becauseArgs));
        return this;
    }
}
