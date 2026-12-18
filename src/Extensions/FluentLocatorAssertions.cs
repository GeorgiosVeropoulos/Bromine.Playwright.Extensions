using System.Text.RegularExpressions;
using Bromine.Playwright.Extensions.Reason;
using Microsoft.Playwright;

namespace Bromine.Playwright.Extensions.Extensions;

public class FluentLocatorAssertions : FluentBase<FluentLocatorAssertions>
{
    
    private readonly ILocator _locator;
    
    public FluentLocatorAssertions(ILocator locator, bool negateNext = false)
    {
        _locator = locator;
        NegateNext = negateNext;
    }

    /// <summary>
    /// Asserts that the locator points to an attached DOM node.
    /// See <see cref="ILocatorAssertions.ToBeAttachedAsync"/>.
    /// </summary>
    public FluentLocatorAssertions BeAttachedAsync(LocatorAssertionsToBeAttachedOptions? options = null,
        string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToBeAttachedAsync(options)
                : Expect(_locator).ToBeAttachedAsync(options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the checkbox locator is checked.
    /// See <see cref="ILocatorAssertions.ToBeCheckedAsync"/>.
    /// </summary>
    public FluentLocatorAssertions BeCheckedAsync(LocatorAssertionsToBeCheckedOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToBeCheckedAsync(options)
                : Expect(_locator).ToBeCheckedAsync(options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to a disabled element.
    /// See <see cref="ILocatorAssertions.ToBeDisabledAsync"/>.
    /// </summary>
    public FluentLocatorAssertions BeDisabledAsync(LocatorAssertionsToBeDisabledOptions? options = null,
        string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToBeDisabledAsync(options)
                : Expect(_locator).ToBeDisabledAsync(options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an editable element.
    /// See <see cref="ILocatorAssertions.ToBeEditableAsync"/>.
    /// </summary>
    public FluentLocatorAssertions BeEditableAsync(LocatorAssertionsToBeEditableOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToBeEditableAsync(options)
                : Expect(_locator).ToBeEditableAsync(options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an empty editable element or to a DOM node that has no text.
    /// See <see cref="ILocatorAssertions.ToBeEmptyAsync"/>.
    /// </summary>
    public FluentLocatorAssertions BeEmptyAsync(LocatorAssertionsToBeEmptyOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToBeEmptyAsync(options)
                : Expect(_locator).ToBeEmptyAsync(options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an enabled element.
    /// See <see cref="ILocatorAssertions.ToBeEnabledAsync"/>.
    /// </summary>
    public FluentLocatorAssertions BeEnabledAsync(LocatorAssertionsToBeEnabledOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToBeEnabledAsync(options)
                : Expect(_locator).ToBeEnabledAsync(options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to a focused DOM node.
    /// See <see cref="ILocatorAssertions.ToBeFocusedAsync"/>.
    /// </summary>
    public FluentLocatorAssertions BeFocusedAsync(LocatorAssertionsToBeFocusedOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToBeFocusedAsync(options)
                : Expect(_locator).ToBeFocusedAsync(options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to a hidden element (not visible).
    /// See <see cref="ILocatorAssertions.ToBeHiddenAsync"/>.
    /// </summary>
    public FluentLocatorAssertions BeHiddenAsync(LocatorAssertionsToBeHiddenOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
       AddStep(() => negate 
           ? Expect(_locator).Not.ToBeHiddenAsync() 
           : Expect(_locator).ToBeHiddenAsync(),
           new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element that intersects the viewport.
    /// See <see cref="ILocatorAssertions.ToBeInViewportAsync"/>.
    /// </summary>
    public FluentLocatorAssertions BeInViewportAsync(LocatorAssertionsToBeInViewportOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToBeInViewportAsync(options)
                : Expect(_locator).ToBeInViewportAsync(options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to a visible element.
    /// See <see cref="ILocatorAssertions.ToBeVisibleAsync"/>.
    /// </summary>
    public FluentLocatorAssertions BeVisibleAsync(LocatorAssertionsToBeVisibleOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToBeVisibleAsync(options)
                : Expect(_locator).ToBeVisibleAsync(options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element that contains the given CSS class.
    /// See <see cref="ILocatorAssertions.ToContainClassAsync(string, LocatorAssertionsToContainClassOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions ContainClassAsync(string expected, LocatorAssertionsToContainClassOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToContainClassAsync(expected, options)
                : Expect(_locator).ToContainClassAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element that contains the given CSS class.
    /// See <see cref="ILocatorAssertions.ToContainClassAsync(IEnumerable{string}, LocatorAssertionsToContainClassOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions ContainClassAsync(IEnumerable<string> expected, LocatorAssertionsToContainClassOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToContainClassAsync(expected, options)
                : Expect(_locator).ToContainClassAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Ensures the ILocator points to an element that contains the given text
    /// See <see cref="ILocatorAssertions.ToContainTextAsync(string, LocatorAssertionsToContainTextOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions ContainTextAsync(string expected, LocatorAssertionsToContainTextOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToContainTextAsync(expected, options)
                : Expect(_locator).ToContainTextAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Ensures the ILocator points to an element that contains the given text
    /// See <see cref="ILocatorAssertions.ToContainTextAsync(Regex, LocatorAssertionsToContainTextOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions ContainTextAsync(Regex expected, LocatorAssertionsToContainTextOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToContainTextAsync(expected, options)
                : Expect(_locator).ToContainTextAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Ensures the ILocator points to an element that contains the given text
    /// See <see cref="ILocatorAssertions.ToContainTextAsync(IEnumerable{string}, LocatorAssertionsToContainTextOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions ContainTextAsync(IEnumerable<string> expected,
        LocatorAssertionsToContainTextOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToContainTextAsync(expected, options)
                : Expect(_locator).ToContainTextAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }

    /// <summary>
    /// Ensures the ILocator points to an element that contains the given text
    /// See <see cref="ILocatorAssertions.ToContainTextAsync(IEnumerable{Regex}, LocatorAssertionsToContainTextOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions ContainTextAsync(IEnumerable<Regex> expected,
        LocatorAssertionsToContainTextOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToContainTextAsync(expected, options)
                : Expect(_locator).ToContainTextAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with the given accessible description.
    /// See <see cref="ILocatorAssertions.ToHaveAccessibleDescriptionAsync(string, LocatorAssertionsToHaveAccessibleDescriptionOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveAccessibleDescriptionAsync(string expected, LocatorAssertionsToHaveAccessibleDescriptionOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveAccessibleDescriptionAsync(expected, options)
                : Expect(_locator).ToHaveAccessibleDescriptionAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with an accessible description matching the given regex.
    /// See <see cref="ILocatorAssertions.ToHaveAccessibleDescriptionAsync(Regex, LocatorAssertionsToHaveAccessibleDescriptionOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveAccessibleDescriptionAsync(Regex expected, LocatorAssertionsToHaveAccessibleDescriptionOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveAccessibleDescriptionAsync(expected, options)
                : Expect(_locator).ToHaveAccessibleDescriptionAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with the given accessible error message.
    /// See <see cref="ILocatorAssertions.ToHaveAccessibleErrorMessageAsync(string, LocatorAssertionsToHaveAccessibleErrorMessageOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveAccessibleErrorMessageAsync(string expected, LocatorAssertionsToHaveAccessibleErrorMessageOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveAccessibleErrorMessageAsync(expected, options)
                : Expect(_locator).ToHaveAccessibleErrorMessageAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    
    /// <summary>
    /// Asserts that the locator points to an element with an accessible error message matching the given regex.
    /// See <see cref="ILocatorAssertions.ToHaveAccessibleErrorMessageAsync(Regex, LocatorAssertionsToHaveAccessibleErrorMessageOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveAccessibleErrorMessageAsync(Regex expected, LocatorAssertionsToHaveAccessibleErrorMessageOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveAccessibleErrorMessageAsync(expected, options)
                : Expect(_locator).ToHaveAccessibleErrorMessageAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with the given accessible name.
    /// See <see cref="ILocatorAssertions.ToHaveAccessibleNameAsync(string, LocatorAssertionsToHaveAccessibleNameOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveAccessibleNameAsync(string expected, LocatorAssertionsToHaveAccessibleNameOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveAccessibleNameAsync(expected, options)
                : Expect(_locator).ToHaveAccessibleNameAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with an accessible name matching the given regex.
    /// See <see cref="ILocatorAssertions.ToHaveAccessibleNameAsync(Regex, LocatorAssertionsToHaveAccessibleNameOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveAccessibleNameAsync(Regex expected, LocatorAssertionsToHaveAccessibleNameOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveAccessibleNameAsync(expected, options)
                : Expect(_locator).ToHaveAccessibleNameAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with the given attribute value.
    /// See <see cref="ILocatorAssertions.ToHaveAttributeAsync(string, string, LocatorAssertionsToHaveAttributeOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveAttributeAsync(string name, string expected, LocatorAssertionsToHaveAttributeOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveAttributeAsync(name, expected, options)
                : Expect(_locator).ToHaveAttributeAsync(name, expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with an attribute value matching the given regex.
    /// See <see cref="ILocatorAssertions.ToHaveAttributeAsync(string, Regex, LocatorAssertionsToHaveAttributeOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveAttributeAsync(string name, Regex expected, LocatorAssertionsToHaveAttributeOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveAttributeAsync(name, expected, options)
                : Expect(_locator).ToHaveAttributeAsync(name, expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with the given CSS class.
    /// See <see cref="ILocatorAssertions.ToHaveClassAsync(string, LocatorAssertionsToHaveClassOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveClassAsync(string expected, LocatorAssertionsToHaveClassOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveClassAsync(expected, options)
                : Expect(_locator).ToHaveClassAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with a CSS class matching the given regex.
    /// See <see cref="ILocatorAssertions.ToHaveClassAsync(Regex, LocatorAssertionsToHaveClassOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveClassAsync(Regex expected, LocatorAssertionsToHaveClassOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveClassAsync(expected, options)
                : Expect(_locator).ToHaveClassAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator resolves to an element list where each element's CSS class matches the corresponding string.
    /// See <see cref="ILocatorAssertions.ToHaveClassAsync(IEnumerable{string}, LocatorAssertionsToHaveClassOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveClassAsync(IEnumerable<string> expected, LocatorAssertionsToHaveClassOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveClassAsync(expected, options)
                : Expect(_locator).ToHaveClassAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator resolves to an element list where each element's CSS class matches the corresponding regex.
    /// See <see cref="ILocatorAssertions.ToHaveClassAsync(IEnumerable{Regex}, LocatorAssertionsToHaveClassOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveClassAsync(IEnumerable<Regex> expected, LocatorAssertionsToHaveClassOptions? options = null, string because = "", params object[] becauseArgs)
    { 
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveClassAsync(expected, options)
                : Expect(_locator).ToHaveClassAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
     
    /// <summary>
    /// Asserts that the locator resolves to the given number of DOM nodes.
    /// See <see cref="ILocatorAssertions.ToHaveCountAsync"/>.
    /// </summary>
    public FluentLocatorAssertions HaveCountAsync(int expected, LocatorAssertionsToHaveCountOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveCountAsync(expected, options)
                : Expect(_locator).ToHaveCountAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }

    /// <summary>
    /// Asserts that exactly <paramref name="expected"/> of the locator's elements are visible,
    /// ignoring hidden matches. Delegates to Playwright's <c>ToHaveCountAsync</c> on
    /// <c>ILocator.Visible</c>, so it retries the same way; requires Playwright 1.63 or newer.
    /// For comparisons, chain from the locator: <c>locator.Visible.Should().HaveCountGreaterThanAsync(n)</c>.
    /// </summary>
    public FluentLocatorAssertions HaveVisibleCountAsync(int expected, LocatorAssertionsToHaveCountOptions? options = null,
        string because = "", params object[] becauseArgs)
    {
        var negate = TakeNegate();
        RequireNonNegative(expected, nameof(expected));
        AddStep(() => negate
                ? Expect(_locator.Visible).Not.ToHaveCountAsync(expected, options)
                : Expect(_locator.Visible).ToHaveCountAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }

    /// <summary>
    /// Asserts that the locator resolves to more than <paramref name="expected"/> DOM nodes.
    /// Playwright has no native matcher for this; the count is polled until it holds or
    /// <see cref="Configuration.PlaywrightDefaults.AssertionTimeout"/> elapses, in both directions.
    /// </summary>
    public FluentLocatorAssertions HaveCountGreaterThanAsync(int expected, string because = "", params object[] becauseArgs)
    {
        var negate = TakeNegate();
        RequireNonNegative(expected, nameof(expected));
        return HaveCountMatching(negate, c => c > expected, $"count greater than {expected}", because, becauseArgs);
    }

    /// <summary>
    /// Asserts that the locator resolves to at least <paramref name="expected"/> DOM nodes.
    /// Polled like <see cref="HaveCountGreaterThanAsync"/>.
    /// </summary>
    public FluentLocatorAssertions HaveCountGreaterThanOrEqualToAsync(int expected, string because = "", params object[] becauseArgs)
    {
        var negate = TakeNegate();
        RequireNonNegative(expected, nameof(expected));
        return HaveCountMatching(negate, c => c >= expected, $"count greater than or equal to {expected}", because, becauseArgs);
    }

    /// <summary>
    /// Asserts that the locator resolves to fewer than <paramref name="expected"/> DOM nodes.
    /// Polled like <see cref="HaveCountGreaterThanAsync"/>.
    /// </summary>
    public FluentLocatorAssertions HaveCountLessThanAsync(int expected, string because = "", params object[] becauseArgs)
    {
        var negate = TakeNegate();
        RequireNonNegative(expected, nameof(expected));
        return HaveCountMatching(negate, c => c < expected, $"count less than {expected}", because, becauseArgs);
    }

    /// <summary>
    /// Asserts that the locator resolves to at most <paramref name="expected"/> DOM nodes.
    /// Polled like <see cref="HaveCountGreaterThanAsync"/>.
    /// </summary>
    public FluentLocatorAssertions HaveCountLessThanOrEqualToAsync(int expected, string because = "", params object[] becauseArgs)
    {
        var negate = TakeNegate();
        RequireNonNegative(expected, nameof(expected));
        return HaveCountMatching(negate, c => c <= expected, $"count less than or equal to {expected}", because, becauseArgs);
    }

    /// <summary>
    /// Asserts that the locator resolves to between <paramref name="min"/> and <paramref name="max"/>
    /// DOM nodes, both inclusive. Polled like <see cref="HaveCountGreaterThanAsync"/>.
    /// </summary>
    public FluentLocatorAssertions HaveCountBetweenAsync(int min, int max, string because = "", params object[] becauseArgs)
    {
        var negate = TakeNegate();
        RequireNonNegative(min, nameof(min));
        if (max < min)
            throw new ArgumentOutOfRangeException(nameof(max), max, $"max must be greater than or equal to min ({min}).");
        return HaveCountMatching(negate, c => c >= min && c <= max, $"count between {min} and {max}", because, becauseArgs);
    }

    private FluentLocatorAssertions HaveCountMatching(bool negate, Func<int, bool> predicate, string description, string because, object[] becauseArgs)
    {
        var last = 0;
        AddStep(() => PollUntilAsync(
                async () =>
                {
                    last = await _locator.CountAsync().ConfigureAwait(false);
                    return predicate(last) != negate;
                },
                () => $"Expected {_locator} {(negate ? "not to have" : "to have")} {description}, but found {last}."),
            new Because(because, becauseArgs));
        return this;
    }

    // Reads and clears Not before argument validation, so a call that throws can't leave the next assertion negated.
    private bool TakeNegate()
    {
        var negate = NegateNext;
        NegateNext = false;
        return negate;
    }

    private static void RequireNonNegative(int value, string name)
    {
        if (value < 0)
            throw new ArgumentOutOfRangeException(name, value, "A locator count cannot be negative.");
    }

    /// <summary>
    /// Asserts that the single element the locator resolves to satisfies a JavaScript predicate,
    /// e.g. <c>"el => el.scrollTop > 0"</c>. The predicate receives the element and is re-evaluated
    /// until it returns a truthy value (or, negated, a falsy one). Wraps
    /// <see cref="ILocator.WaitForFunctionAsync"/>; requires Playwright 1.62 or newer.
    /// <para>
    /// Times out after <paramref name="options"/>' <c>Timeout</c>, else
    /// <see cref="Configuration.PlaywrightDefaults.AssertionTimeout"/>. A predicate that throws, or a
    /// locator matching more than one element, fails immediately rather than retrying.
    /// </para>
    /// <para>
    /// The predicate must be synchronous. Playwright counts a returned Promise as truthy, so an
    /// <c>async</c> predicate would always pass; this assertion rejects one with an error instead.
    /// </para>
    /// </summary>
    public FluentLocatorAssertions SatisfyAsync(string predicate, LocatorWaitForFunctionOptions? options = null,
        string because = "", params object[] becauseArgs)
        => SatisfyCore(predicate, null, options, because, becauseArgs);

    /// <summary>
    /// Like <see cref="SatisfyAsync(string, LocatorWaitForFunctionOptions?, string, object[])"/>, passing
    /// <paramref name="arg"/> as the predicate's second parameter, e.g.
    /// <c>SatisfyAsync("(el, w) => el.offsetWidth >= w", 200, null)</c>.
    /// <paramref name="options"/> is required here so a <c>because</c> string can't bind to <paramref name="arg"/>.
    /// Passing <c>null</c> for both <paramref name="arg"/> and <paramref name="options"/> plus a <c>because</c> is
    /// ambiguous (CS0121); use the overload without <paramref name="arg"/> instead.
    /// </summary>
    public FluentLocatorAssertions SatisfyAsync(string predicate, object? arg, LocatorWaitForFunctionOptions? options,
        string because = "", params object[] becauseArgs)
        => SatisfyCore(predicate, arg, options, because, becauseArgs);

    private FluentLocatorAssertions SatisfyCore(string predicate, object? arg, LocatorWaitForFunctionOptions? options,
        string because, object[] becauseArgs)
    {
        var negate = TakeNegate();
        ArgumentException.ThrowIfNullOrWhiteSpace(predicate);
        var timeout = options?.Timeout ?? Configuration.PlaywrightDefaults.AssertionTimeout;
        // One wrapper for both directions: tolerates plain expressions and trailing // comments, and
        // rejects Promises, which WaitForFunctionAsync would otherwise count as truthy and pass.
        var expression =
            $"(el, arg) => {{ const f = ({predicate}\n); const r = typeof f === 'function' ? f(el, arg) : f; " +
            "if (r && typeof r.then === 'function') throw new Error('SatisfyAsync predicates must be synchronous: a returned Promise would always count as truthy.'); " +
            $"return {(negate ? "!r" : "r")}; }}";
        AddStep(async () =>
        {
            try
            {
                await _locator.WaitForFunctionAsync(expression, arg,
                    new LocatorWaitForFunctionOptions { Timeout = timeout }).ConfigureAwait(false);
            }
            catch (System.TimeoutException e)
            {
                throw new PlaywrightAssertionException(
                    $"Expected {_locator} {(negate ? "not to satisfy" : "to satisfy")} `{predicate}`, but it still {(negate ? "did" : "did not")} after {timeout}ms.", e);
            }
        }, new Because(because, becauseArgs));
        return this;
    }

     /// <summary>
     /// Asserts that the locator points to an element with the given computed CSS style.
     /// See <see cref="ILocatorAssertions.ToHaveCSSAsync(string, string, LocatorAssertionsToHaveCSSOptions?)"/>.
     /// </summary>
     public FluentLocatorAssertions HaveCSSAsync(string name, string expected, LocatorAssertionsToHaveCSSOptions? options = null, string because = "", params object[] becauseArgs)
     {
         var negate = NegateNext;
         AddStep(() => negate
                 ? Expect(_locator).Not.ToHaveCSSAsync(name, expected, options)
                 : Expect(_locator).ToHaveCSSAsync(name, expected, options),
             new Because(because, becauseArgs));
         return this;
     }
     
     /// <summary>
     /// Asserts that the locator points to an element with a computed CSS style matching the given regex.
     /// See <see cref="ILocatorAssertions.ToHaveCSSAsync(string, Regex, LocatorAssertionsToHaveCSSOptions?)"/>.
     /// </summary>
     public FluentLocatorAssertions HaveCSSAsync(string name, Regex expected, LocatorAssertionsToHaveCSSOptions? options = null, string because = "", params object[] becauseArgs)
     {
         var negate = NegateNext;
         AddStep(() => negate
                 ? Expect(_locator).Not.ToHaveCSSAsync(name, expected, options)
                 : Expect(_locator).ToHaveCSSAsync(name, expected, options),
             new Because(because, becauseArgs));
         return this;
     }
     
    /// <summary>
    /// Asserts that the locator points to an element with the given DOM node ID.
    /// See <see cref="ILocatorAssertions.ToHaveIdAsync(string, LocatorAssertionsToHaveIdOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveIdAsync(string id, LocatorAssertionsToHaveIdOptions? options = null, string because = "", params object[] becauseArgs)
    { 
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveIdAsync(id, options)
                : Expect(_locator).ToHaveIdAsync(id, options),
            new Because(because, becauseArgs));
        return this;
    }
     
    /// <summary>
    /// Asserts that the locator points to an element with a DOM node ID matching the given regex.
    /// See <see cref="ILocatorAssertions.ToHaveIdAsync(Regex, LocatorAssertionsToHaveIdOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveIdAsync(Regex id, LocatorAssertionsToHaveIdOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveIdAsync(id, options)
                : Expect(_locator).ToHaveIdAsync(id, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with the given JavaScript property.
    /// See <see cref="ILocatorAssertions.ToHaveJSPropertyAsync"/>.
    /// </summary>
    public FluentLocatorAssertions HaveJSPropertyAsync(string name, object value, LocatorAssertionsToHaveJSPropertyOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveJSPropertyAsync(name, value, options)
                : Expect(_locator).ToHaveJSPropertyAsync(name, value, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with the given ARIA role.
    /// See <see cref="ILocatorAssertions.ToHaveRoleAsync"/>.
    /// </summary>
    public FluentLocatorAssertions HaveRoleAsync(AriaRole role, LocatorAssertionsToHaveRoleOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveRoleAsync(role, options)
                : Expect(_locator).ToHaveRoleAsync(role, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with the given text.
    /// See <see cref="ILocatorAssertions.ToHaveTextAsync(string, LocatorAssertionsToHaveTextOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveTextAsync(string expected, LocatorAssertionsToHaveTextOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveTextAsync(expected, options)
                : Expect(_locator).ToHaveTextAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with text matching the given regex.
    /// See <see cref="ILocatorAssertions.ToHaveTextAsync(Regex, LocatorAssertionsToHaveTextOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveTextAsync(Regex expected, LocatorAssertionsToHaveTextOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveTextAsync(expected, options)
                : Expect(_locator).ToHaveTextAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator resolves to an element list where each element's text matches the corresponding string.
    /// See <see cref="ILocatorAssertions.ToHaveTextAsync(IEnumerable{string}, LocatorAssertionsToHaveTextOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveTextAsync(IEnumerable<string> expected, LocatorAssertionsToHaveTextOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveTextAsync(expected, options)
                : Expect(_locator).ToHaveTextAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator resolves to an element list where each element's text matches the corresponding regex.
    /// See <see cref="ILocatorAssertions.ToHaveTextAsync(IEnumerable{Regex}, LocatorAssertionsToHaveTextOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveTextAsync(IEnumerable<Regex> expected, LocatorAssertionsToHaveTextOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveTextAsync(expected, options)
                : Expect(_locator).ToHaveTextAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with the given input value.
    /// See <see cref="ILocatorAssertions.ToHaveValueAsync(string, LocatorAssertionsToHaveValueOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveValueAsync(string value, LocatorAssertionsToHaveValueOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveValueAsync(value, options)
                : Expect(_locator).ToHaveValueAsync(value, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element with an input value matching the given regex.
    /// See <see cref="ILocatorAssertions.ToHaveValueAsync(Regex, LocatorAssertionsToHaveValueOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveValueAsync(Regex value, LocatorAssertionsToHaveValueOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveValueAsync(value, options)
                : Expect(_locator).ToHaveValueAsync(value, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to multi-select/combobox and the selected values match the given strings.
    /// See <see cref="ILocatorAssertions.ToHaveValuesAsync(IEnumerable{string}, LocatorAssertionsToHaveValuesOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveValuesAsync(IEnumerable<string> values, LocatorAssertionsToHaveValuesOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveValuesAsync(values, options)
                : Expect(_locator).ToHaveValuesAsync(values, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to multi-select/combobox and the selected values match the given regexes.
    /// See <see cref="ILocatorAssertions.ToHaveValuesAsync(IEnumerable{Regex}, LocatorAssertionsToHaveValuesOptions?)"/>.
    /// </summary>
    public FluentLocatorAssertions HaveValuesAsync(IEnumerable<Regex> values, LocatorAssertionsToHaveValuesOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToHaveValuesAsync(values, options)
                : Expect(_locator).ToHaveValuesAsync(values, options),
            new Because(because, becauseArgs));
        return this;
    }
    
    /// <summary>
    /// Asserts that the locator points to an element that matches the given accessibility snapshot.
    /// See <see cref="ILocatorAssertions.ToMatchAriaSnapshotAsync"/>.
    /// </summary>
    public FluentLocatorAssertions MatchAriaSnapshotAsync(string expected, LocatorAssertionsToMatchAriaSnapshotOptions? options = null, string because = "", params object[] becauseArgs)
    {
        var negate = NegateNext;
        AddStep(() => negate
                ? Expect(_locator).Not.ToMatchAriaSnapshotAsync(expected, options)
                : Expect(_locator).ToMatchAriaSnapshotAsync(expected, options),
            new Because(because, becauseArgs));
        return this;
    }

    /// <summary>Re-run <paramref name="block"/> until every assertion in it passes or <paramref name="timeout"/> (default <see cref="Configuration.PlaywrightDefaults.ToPassTimeout"/>) elapses; wraps <c>Expect(callback).ToPassAsync()</c>, cannot be negated. Playwright 1.66+.</summary>
    public FluentLocatorAssertions AllPassAsync(
        Func<ILocator, Task> block,
        TimeSpan? timeout = null,
        IEnumerable<TimeSpan>? intervals = null,
        string because = "", params object[] becauseArgs)
    {
        ArgumentNullException.ThrowIfNull(block);
        AddRetryBlockStep(() => block(_locator), timeout, intervals, new Because(because, becauseArgs));
        return this;
    }
}
