using System.IO;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Microsoft.Playwright.MSTest;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Relicx.PlaywrightSupport.MSTest
{
    /// <summary>
    /// Drop-in replacement for <see cref="PageTest"/> (MSTest) that forces Playwright
    /// trace + video + screenshot-on-failure capture for every test — the C#
    /// equivalent of the JS runner's injected <c>use: { trace:'on', video:'on' }</c>.
    /// <para/>
    /// Onboarding is a single one-time edit: change <c>: PageTest</c> to
    /// <c>: RelicxPageTest</c>. Test bodies are untouched. Artifacts are written to
    /// <c>test-results/&lt;slug&gt;/</c>, keyed by the test's name, where the Relicx
    /// VSTest logger and uploader pick them up and surface the Trace Viewer link.
    /// <para/>
    /// Ordering relies on MSTest running base-class <c>[TestInitialize]</c> before
    /// derived and derived <c>[TestCleanup]</c> before base: capture starts after the
    /// Playwright base has created <see cref="ContextTest.Context"/>/<see cref="PageTest.Page"/>,
    /// and stops (plus the failure screenshot) while they are still open, before the
    /// base closes the context and flushes the recorded video.
    /// <para/>
    /// <b>Data-driven note:</b> MSTest exposes only the method name via
    /// <see cref="TestContext.TestName"/>, so <c>[DataRow]</c> rows share one artifact
    /// directory (unlike xUnit <c>[Theory]</c> / NUnit <c>[TestCase]</c>, whose display
    /// names include the arguments). Per-row trace separation for MSTest data rows is
    /// therefore best-effort.
    /// <para/>
    /// <b>TestContext note:</b> this base intentionally does <b>not</b> declare its own
    /// <c>TestContext</c> — it reuses the one Playwright's own MSTest base
    /// (<c>WorkerAwareTest</c>) declares and MSTest injects. Declaring a second
    /// <c>public TestContext TestContext</c> anywhere in the hierarchy shadows the
    /// base's, so MSTest populates only the derived copy and Playwright's teardown
    /// (<c>TestOK()</c>) reads a null context and throws <c>NullReferenceException</c> —
    /// failing every test after the body already passed. So do <b>not</b> add your own
    /// <c>TestContext</c> property to your test class.
    /// <para/>
    /// Suites that create their own <see cref="IBrowserContext"/> (custom fixtures)
    /// can't use a base class — they call
    /// <see cref="RelicxCapture.BeginAsync(IBrowserContext, string, RelicxCaptureOptions?)"/>
    /// instead.
    /// </summary>
    public abstract class RelicxPageTest : PageTest
    {
        private string _dir = string.Empty;

        private string CurrentDisplayName()
        {
            try
            {
                // Inherited from Playwright's WorkerAwareTest and injected by MSTest;
                // we deliberately don't redeclare it (see the TestContext note above).
                var name = TestContext?.TestName;
                return string.IsNullOrWhiteSpace(name) ? "test" : name!;
            }
            catch
            {
                return "test";
            }
        }

        /// <summary>Route Playwright's video recording into the scanned artifact dir.</summary>
        public override BrowserNewContextOptions ContextOptions()
        {
            var options = base.ContextOptions() ?? new BrowserNewContextOptions();
            options.RecordVideoDir = RelicxArtifacts.DirectoryFor(CurrentDisplayName());
            return options;
        }

        [TestInitialize]
        public async Task RelicxStartCaptureAsync()
        {
            _dir = RelicxArtifacts.DirectoryFor(CurrentDisplayName());
            try
            {
                await Context.Tracing.StartAsync(new TracingStartOptions
                {
                    Title = CurrentDisplayName(),
                    Screenshots = true,
                    Snapshots = true,
                    Sources = true,
                }).ConfigureAwait(false);
            }
            catch
            {
                // Best-effort: never fail a test because capture couldn't start.
            }
        }

        [TestCleanup]
        public async Task RelicxStopCaptureAsync()
        {
            try
            {
                if (TestContext?.CurrentTestOutcome == UnitTestOutcome.Failed)
                {
                    try
                    {
                        await Page.ScreenshotAsync(new PageScreenshotOptions
                        {
                            Path = Path.Combine(_dir, "screenshot-failed.png"),
                            FullPage = true,
                        }).ConfigureAwait(false);
                    }
                    catch
                    {
                        // best-effort
                    }
                }

                await Context.Tracing.StopAsync(new TracingStopOptions
                {
                    Path = Path.Combine(_dir, "trace.zip"),
                }).ConfigureAwait(false);
            }
            catch
            {
                // best-effort
            }

            // Closing the context (in the base [TestCleanup], which runs after this
            // one) flushes the recorded video into _dir, where the logger's directory
            // scan finds and attaches it.
        }
    }
}
