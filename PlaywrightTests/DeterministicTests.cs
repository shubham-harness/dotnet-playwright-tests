using System.Threading.Tasks;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using Relicx.PlaywrightSupport.NUnit;

namespace PlaywrightTests;

// Deterministic demo suite: every run yields exactly 4 passed + 1 failed with
// NO network access — every page is built in-memory via SetContentAsync. Use it
// for clean, repeatable Relicx demos where flaky public repos would add noise.
// The failing test fails on purpose (see MissingStatusBanner_FailsOnPurpose).
// 5 tests (> the org's 4 default shards) so this branch also exercises the
// "tests >= shards -> no cap" path.
//
// FW2: derives from Relicx.PlaywrightSupport.NUnit.RelicxPageTest (instead of the
// plain Microsoft.Playwright.NUnit.PageTest) so trace/video/screenshot capture is
// on for every test — the one-line NUnit onboarding edit.
[Parallelizable(ParallelScope.Self)]
public class DeterministicTests : RelicxPageTest
{
    private const string DemoPage = @"
<!doctype html>
<html>
  <head><title>Relicx Demo</title></head>
  <body>
    <h1 id='heading'>Relicx</h1>
    <p id='total'>3</p>
    <button id='submit'>Submit</button>
  </body>
</html>";

    [Test]
    public async Task RendersHeading_Passes()
    {
        await Page.SetContentAsync(DemoPage);
        await Expect(Page.Locator("#heading")).ToHaveTextAsync("Relicx");
    }

    [Test]
    public async Task ShowsComputedTotal_Passes()
    {
        await Page.SetContentAsync(DemoPage);
        await Expect(Page.Locator("#total")).ToHaveTextAsync("3");
    }

    [Test]
    public async Task HasSubmitButton_Passes()
    {
        await Page.SetContentAsync(DemoPage);
        await Expect(Page.Locator("#submit")).ToBeVisibleAsync();
    }

    [Test]
    public async Task TitleIsRelicxDemo_Passes()
    {
        await Page.SetContentAsync(DemoPage);
        await Expect(Page).ToHaveTitleAsync("Relicx Demo");
    }

    [Test]
    public async Task MissingStatusBanner_FailsOnPurpose()
    {
        // The demo page intentionally has no #status element, so this assertion
        // fails every time. A short timeout keeps the failure fast (~1.5s)
        // instead of waiting out the default 5s assertion timeout.
        await Page.SetContentAsync(DemoPage);
        await Expect(Page.Locator("#status")).ToBeVisibleAsync(new() { Timeout = 1500 });
    }
}
