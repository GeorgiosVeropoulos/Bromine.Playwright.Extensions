using System.Runtime.CompilerServices;
using Microsoft.Playwright;

namespace Bromine.Playwright.Extensions.Extensions;

/// <summary>First step of <c>request.Send(…)</c>: say what the response must pass with <see cref="Until(Func{IAPIResponse, FluentAPIResponseAssertions})"/>.</summary>
public sealed class ResponseRetryBuilder
{
    private readonly IAPIRequestContext _request;
    private readonly Func<IAPIRequestContext, Task<IAPIResponse>> _send;

    internal ResponseRetryBuilder(IAPIRequestContext request, Func<IAPIRequestContext, Task<IAPIResponse>> send)
    {
        _request = request;
        _send = send;
    }

    /// <summary>Re-send until the response passes this <c>.Should()</c> chain.</summary>
    public ResponseRetry Until(Func<IAPIResponse, FluentAPIResponseAssertions> assert)
    {
        ArgumentNullException.ThrowIfNull(assert);
        return new ResponseRetry(_request, _send, async response => await assert(response));
    }

    /// <summary>Re-send until <paramref name="assert"/> completes without throwing.</summary>
    public ResponseRetry Until(Func<IAPIResponse, Task> assert)
    {
        ArgumentNullException.ThrowIfNull(assert);
        return new ResponseRetry(_request, _send, assert);
    }
}

/// <summary>A configured retry; await it to send, and get back the response that passed (failed ones are disposed). Playwright 1.66+.</summary>
public sealed class ResponseRetry
{
    private readonly IAPIRequestContext _request;
    private readonly Func<IAPIRequestContext, Task<IAPIResponse>> _send;
    private readonly Func<IAPIResponse, Task> _assert;
    private TimeSpan? _timeout;
    private IReadOnlyList<TimeSpan>? _intervals;
    private Task<IAPIResponse>? _run;

    internal ResponseRetry(IAPIRequestContext request, Func<IAPIRequestContext, Task<IAPIResponse>> send, Func<IAPIResponse, Task> assert)
    {
        _request = request;
        _send = send;
        _assert = assert;
    }

    /// <summary>Give up after <paramref name="timeout"/> (default <see cref="Configuration.PlaywrightDefaults.ToPassTimeout"/>; <see cref="TimeSpan.Zero"/> means no limit).</summary>
    public ResponseRetry Within(TimeSpan timeout)
    {
        EnsureNotStarted();
        if (timeout < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(timeout), timeout, "Timeout cannot be negative; use TimeSpan.Zero for no timeout.");
        _timeout = timeout;
        return this;
    }

    /// <summary>Wait these delays between attempts, repeating the last (Playwright's default: 100, 250, 500, 1000 ms).</summary>
    public ResponseRetry Every(params TimeSpan[] intervals)
    {
        EnsureNotStarted();
        ArgumentNullException.ThrowIfNull(intervals);
        if (intervals.Length == 0)
            throw new ArgumentException("Give at least one interval.", nameof(intervals));
        if (intervals.Any(i => i < TimeSpan.Zero))
            throw new ArgumentOutOfRangeException(nameof(intervals), "Intervals cannot be negative.");
        _intervals = intervals.ToArray();
        return this;
    }

    /// <summary>Sends on first await; awaiting again returns the same result without re-sending.</summary>
    public TaskAwaiter<IAPIResponse> GetAwaiter() => (_run ??= RunAsync()).GetAwaiter();

    private void EnsureNotStarted()
    {
        if (_run != null)
            throw new InvalidOperationException("This retry has already been awaited; configure Within/Every before awaiting.");
    }

    private async Task<IAPIResponse> RunAsync()
    {
        IAPIResponse? passed = null;
        await RetryBlock.RunAsync(async () =>
        {
            var response = await _send(_request).ConfigureAwait(false);
            try
            {
                await _assert(response).ConfigureAwait(false);
            }
            catch
            {
                await response.DisposeAsync().ConfigureAwait(false);
                throw;
            }
            passed = response;
        }, RetryBlock.Options(_timeout, _intervals)).ConfigureAwait(false);

        return passed!;
    }
}
