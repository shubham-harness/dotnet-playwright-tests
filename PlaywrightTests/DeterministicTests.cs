using System.Threading.Tasks;
using Microsoft.Playwright;
using Microsoft.Playwright.MSTest;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Relicx.PlaywrightSupport.MSTest;

namespace PlaywrightTests;

// Deterministic demo (MSTest): 2 passed + 1 failed, NO network access — every page
// is built in-memory via SetContentAsync. This variant exercises the third .NET
// test framework (MSTest, alongside NUnit and xUnit v3) end-to-end: VSTest FQN
// discovery, dotnet-test --filter sharding, the shard cap, and pass/fail results.
// The failing test fails on purpose.
//
// FW2: derives from Relicx.PlaywrightSupport.MSTest.RelicxPageTest (instead of the
// plain Microsoft.Playwright.MSTest.PageTest) so trace/video/screenshot capture is
// on for every test — the one-line MSTest onboarding edit.
[TestClass]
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

    [TestMethod]
    public async Task RendersHeading_Passes()
    {
        await Page.SetContentAsync(DemoPage);
        await Expect(Page.Locator("#heading")).ToHaveTextAsync("Relicx");
    }

    [TestMethod]
    public async Task ShowsComputedTotal_Passes()
    {
        await Page.SetContentAsync(DemoPage);
        await Expect(Page.Locator("#total")).ToHaveTextAsync("3");
    }

    [TestMethod]
    public async Task MissingStatusBanner_FailsOnPurpose()
    {
        // The demo page intentionally has no #status element, so this assertion
        // fails every time. A short timeout keeps the failure fast (~1.5s).
        await Page.SetContentAsync(DemoPage);
        await Expect(Page.Locator("#status")).ToBeVisibleAsync(new() { Timeout = 1500 });
    }
}
