using System.Diagnostics;
using Bromine.Playwright.Extensions.Extensions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Bromine.Playwright.Extensions.Tests.Extensions;

public class PageDialogClosedTests : TestBase
{
    public PageDialogClosedTests(BrowserType browser) : base(browser) { }

    [SetUp]
    public async Task DialogButtons()
    {
        await Page.SetContentAsync(
            "<button id='alert' onclick=\"alert('hello')\">alert</button>" +
            "<button id='confirm' onclick=\"document.body.dataset.answer = confirm('sure?')\">confirm</button>" +
            "<button id='later' onclick=\"setTimeout(() => alert('later'), 300)\">later</button>" +
            "<button id='none'>none</button>");
    }

    [Test]
    public async Task WaitForDialogClosedAsync_ShouldReturnTheDialog_AfterHandlerAccepts()
    {
        Page.Dialog += async (_, d) => await d.AcceptAsync();

        var dialog = await Page.WaitForDialogClosedAsync(() => Page.ClickAsync("#alert"));

        Assert.That(dialog.Type, Is.EqualTo(DialogType.Alert));
        Assert.That(dialog.Message, Is.EqualTo("hello"));
    }

    [Test]
    public async Task WaitForDialogClosedAsync_ShouldWaitForASlowHandler()
    {
        var handlerDone = false;
        Page.Dialog += async (_, d) =>
        {
            await Task.Delay(300);
            handlerDone = true;
            await d.DismissAsync();
        };

        await Page.WaitForDialogClosedAsync(() => Page.ClickAsync("#confirm"));

        Assert.That(handlerDone, Is.True);
        Assert.That(await Page.EvaluateAsync<string>("document.body.dataset.answer"), Is.EqualTo("false"));
    }

    [Test]
    public async Task WaitForDialogClosedAsync_ShouldCount_PlaywrightsAutoDismiss()
    {
        // No Dialog handler: Playwright dismisses the dialog itself, which still closes it.
        var dialog = await Page.WaitForDialogClosedAsync(() => Page.ClickAsync("#confirm"));

        Assert.That(dialog.Type, Is.EqualTo(DialogType.Confirm));
        Assert.That(await Page.EvaluateAsync<string>("document.body.dataset.answer"), Is.EqualTo("false"));
    }

    [Test]
    public async Task WaitForDialogClosedAsync_ShouldWait_ForADialogOpenedAfterTheActionReturns()
    {
        var dialog = await Page.WaitForDialogClosedAsync(() => Page.ClickAsync("#later"));

        Assert.That(dialog.Message, Is.EqualTo("later"));
    }

    [Test]
    public void WaitForDialogClosedAsync_ShouldTimeOut_WhenNoDialogOpens()
    {
        var stopwatch = Stopwatch.StartNew();

        var ex = Assert.ThrowsAsync<TimeoutException>(
            async () => await Page.WaitForDialogClosedAsync(() => Page.ClickAsync("#none"), timeoutMs: 500));

        Assert.That(ex!.Message, Does.Contain("No dialog was closed within 500ms"));
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(3_000));
    }

    [Test]
    public async Task WaitForDialogClosedAsync_ShouldFailFast_WhenThePageCloses()
    {
        var page = await Context.NewPageAsync();
        await page.SetContentAsync("<button>none</button>");
        var stopwatch = Stopwatch.StartNew();

        var ex = Assert.ThrowsAsync<PlaywrightException>(async () => await page.WaitForDialogClosedAsync(async () =>
        {
            await page.ClickAsync("button");
            _ = Task.Delay(200).ContinueWith(_ => page.CloseAsync());
        }, timeoutMs: 10_000));

        Assert.That(ex!.Message, Does.Contain("closed or crashed"));
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(5_000));
    }

    [Test]
    public async Task WaitForDialogClosedAsync_ZeroTimeout_ShouldWaitIndefinitely()
    {
        var dialog = await Page.WaitForDialogClosedAsync(() => Page.ClickAsync("#later"), timeoutMs: 0);

        Assert.That(dialog.Message, Is.EqualTo("later"));
    }

    [Test]
    public void WaitForDialogClosedAsync_ShouldReject_NegativeTimeout()
    {
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            async () => await Page.WaitForDialogClosedAsync(() => Page.ClickAsync("#alert"), timeoutMs: -5));
    }

    [Test]
    public void WaitForDialogClosedAsync_ShouldPropagate_ActionFailures()
    {
        Assert.ThrowsAsync<InvalidOperationException>(
            async () => await Page.WaitForDialogClosedAsync(() => throw new InvalidOperationException("boom")));
    }

    [Test]
    public void WaitForDialogClosedAsync_ShouldReject_NullAction()
    {
        Assert.ThrowsAsync<ArgumentNullException>(async () => await Page.WaitForDialogClosedAsync(null!));
    }
}
