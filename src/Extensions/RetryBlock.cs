using Microsoft.Playwright;

namespace Bromine.Playwright.Extensions.Extensions;

/// <summary>Validates retry-block arguments and turns them into <see cref="FunctionAssertionsToPassOptions"/>.</summary>
internal static class RetryBlock
{
    /// <summary>Validate eagerly and snapshot <paramref name="intervals"/>, so later changes to the caller's list have no effect.</summary>
    public static FunctionAssertionsToPassOptions Options(TimeSpan? timeout, IEnumerable<TimeSpan>? intervals)
    {
        if (timeout < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(timeout), timeout, "Timeout cannot be negative; use TimeSpan.Zero for no timeout.");

        var intervalsMs = intervals?.Select(i => i < TimeSpan.Zero
                ? throw new ArgumentOutOfRangeException(nameof(intervals), i, "Intervals cannot be negative.")
                : (int)i.TotalMilliseconds)
            .ToList();

        return new FunctionAssertionsToPassOptions
        {
            Timeout = timeout is { } t ? (float)t.TotalMilliseconds : null,
            Intervals = intervalsMs
        };
    }

    /// <summary>Run <paramref name="block"/> through <c>Expect(callback).ToPassAsync()</c> with already-built options.</summary>
    public static Task RunAsync(Func<Task> block, FunctionAssertionsToPassOptions options)
        => Microsoft.Playwright.Assertions.Expect(block).ToPassAsync(options);
}
