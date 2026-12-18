using System.Diagnostics;
using System.Runtime.CompilerServices;
using Bromine.Playwright.Extensions.Configuration;
using Microsoft.Playwright;

namespace Bromine.Playwright.Extensions.Extensions;


/// <summary>
///  Base class for fluent assertion builders, allowing chaining of multiple assertions with "because" messages and proper exception handling.
///  Methods can be chained and will be executed in sequence when the final assertion is awaited.
/// If any assertion fails, the provided "because" message will be included in the exception for better context.
/// </summary>
public class FluentBase<TSelf> : ICriticalNotifyCompletion where TSelf : FluentBase<TSelf>
{
    private readonly List<(Func<Task> Step, IBecause because)> _steps = new();
    private Task? _runTask;
    protected bool NegateNext = false;

    protected void AddStep(Func<Task> step, IBecause because)
    {
        NegateNext = false;
        _steps.Add((step, because));
    }
    
    public TSelf Not
    {
        get
        {
            NegateNext = !NegateNext;
            return (TSelf) this;
        }
    }

    [StackTraceHidden]
    private Task Run() => _runTask ??= RunCore();
    
    /// <summary>
    /// Runs the chained tasks sequentially, catching any PlaywrightExceptions and rethrowing them with the appropriate "because" message if provided.
    /// </summary>
    /// <exception cref="PlaywrightException"></exception>
    [StackTraceHidden]
    private async Task RunCore()
    {
        foreach (var (step, because) in _steps)
        {
            try
            {
                await step().ConfigureAwait(false);
            }
            catch (PlaywrightException e)
            {
                if (string.IsNullOrWhiteSpace(because.Message))
                    throw;

                string formattedBecause;
                try
                {
                    formattedBecause = because.Args.Length > 0
                        ? string.Format(because.Message, because.Args)
                        : because.Message;
                }
                catch (FormatException)
                {
                    // Fall back to the raw message if the format string is invalid,
                    // so we never mask the underlying assertion failure.
                    formattedBecause = because.Message;
                }

                // Keep Playwright's exception type: an assertion failure stays PlaywrightAssertionException.
                var message = $"{formattedBecause}\n{e.Message}";
                throw e is PlaywrightAssertionException
                    ? new PlaywrightAssertionException(message, e)
                    : new PlaywrightException(message, e);
            }
        }
    }
    
    /// <summary>
    /// Polls <paramref name="condition"/> until it holds or the assertion timeout elapses,
    /// mirroring how Playwright's own web-first assertions retry.
    /// </summary>
    protected static async Task PollUntilAsync(Func<Task<bool>> condition, Func<string> failureMessage)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(PlaywrightDefaults.AssertionTimeout);
        while (true)
        {
            if (await condition().ConfigureAwait(false))
                return;

            if (DateTime.UtcNow >= deadline)
                throw new PlaywrightAssertionException(failureMessage());

            await Task.Delay(PlaywrightDefaults.PollIntervalMs).ConfigureAwait(false);
        }
    }

    /// <summary>Queue <paramref name="block"/> as one step retried by <c>Expect(callback).ToPassAsync()</c>; cannot be negated.</summary>
    protected void AddRetryBlockStep(
        Func<Task> block,
        TimeSpan? timeout,
        IEnumerable<TimeSpan>? intervals,
        IBecause because,
        [CallerMemberName] string caller = "")
    {
        ArgumentNullException.ThrowIfNull(block);
        if (NegateNext)
        {
            NegateNext = false;
            throw new NotSupportedException(
                $"{caller} cannot be negated: \"the block never passes\" is not something a retry can prove. Negate the assertions inside the block instead.");
        }
        if (timeout < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(timeout), timeout, "Timeout cannot be negative; use TimeSpan.Zero for no timeout.");

        // Snapshot now, so a caller mutating its list later can't change a queued step.
        var intervalsMs = intervals?.Select(i => i < TimeSpan.Zero
                ? throw new ArgumentOutOfRangeException(nameof(intervals), i, "Intervals cannot be negative.")
                : (int)i.TotalMilliseconds)
            .ToList();

        AddStep(() => Microsoft.Playwright.Assertions.Expect(block).ToPassAsync(new FunctionAssertionsToPassOptions
        {
            Timeout = timeout is { } t ? (float)t.TotalMilliseconds : null,
            Intervals = intervalsMs
        }), because);
    }

    protected ILocatorAssertions Expect(ILocator locator) => Microsoft.Playwright.Assertions.Expect(locator);
    protected IPageAssertions Expect(IPage page) => Microsoft.Playwright.Assertions.Expect(page);
    protected IAPIResponseAssertions Expect(IAPIResponse response) => Microsoft.Playwright.Assertions.Expect(response);
    
    
    public FluentBase<TSelf> GetAwaiter() => this;
    public bool IsCompleted => Run().IsCompleted;
    public void OnCompleted(Action continuation) => Run().GetAwaiter().OnCompleted(continuation);
    public void UnsafeOnCompleted(Action continuation) => Run().GetAwaiter().UnsafeOnCompleted(continuation);

    [StackTraceHidden]
    public void GetResult() => Run().GetAwaiter().GetResult();
}
