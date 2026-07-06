using System.Threading.Tasks;
using Microsoft.Playwright;
using Relicx.PlaywrightSupport.Xunit;
using Xunit;

namespace PlaywrightTests;

// Deterministic tracing demo (xUnit v3): 2 passed + 1 failed, NO network access —
// every page is built in-memory via SetContentAsync. The class inherits
// RelicxPageTest (the one-line onboarding change), so every test captures
// trace + video + screenshot-on-failure, giving a clickable Trace Viewer link
// per test in the Relicx Overview. The failing test fails on purpose.
public class TracingTests : RelicxPageTest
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

    [Fact]
    public async Task RendersHeading_Passes()
    {
        await Page.SetContentAsync(DemoPage);
        await Expect(Page.Locator("#heading")).ToHaveTextAsync("Relicx");
    }

    [Fact]
    public async Task ShowsComputedTotal_Passes()
    {
        await Page.SetContentAsync(DemoPage);
        await Expect(Page.Locator("#total")).ToHaveTextAsync("3");
    }

    [Fact]
    public async Task MissingStatusBanner_FailsOnPurpose()
    {
        // The demo page intentionally has no #status element, so this assertion
        // fails every time. A short timeout keeps the failure fast (~1.5s).
        await Page.SetContentAsync(DemoPage);
        await Expect(Page.Locator("#status")).ToBeVisibleAsync(new() { Timeout = 1500 });
    }
}
