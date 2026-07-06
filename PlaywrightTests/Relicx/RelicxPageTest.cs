using System.IO;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using Xunit;

namespace Relicx.PlaywrightSupport.Xunit
{
    /// <summary>
    /// Drop-in replacement for <see cref="PageTest"/> that forces Playwright
    /// trace + video + screenshot-on-failure capture for every test — the C#
    /// equivalent of the JS runner's injected <c>use: { trace:'on', video:'on' }</c>.
    /// <para/>
    /// Onboarding is a single one-time edit: change <c>: PageTest</c> to
    /// <c>: RelicxPageTest</c>. Test bodies are untouched. Artifacts are written to
    /// <c>test-results/&lt;slug&gt;/</c>, keyed by the test's display name (so each
    /// <c>[Theory]</c> data row gets its own trace), where the Relicx VSTest logger
    /// and uploader pick them up and surface the Trace Viewer link per test.
    /// <para/>
    /// Suites that create their own <see cref="IBrowserContext"/> (custom fixtures)
    /// can't use a base class — they call
    /// <see cref="RelicxCapture.BeginAsync(IBrowserContext, string, RelicxCaptureOptions?)"/>
    /// instead.
    /// </summary>
    public abstract class RelicxPageTest : PageTest
    {
        private string _dir = string.Empty;

        private static string CurrentDisplayName()
        {
            try
            {
                var name = TestContext.Current?.Test?.TestDisplayName;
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

        /// <inheritdoc/>
        public override async ValueTask InitializeAsync()
        {
            await base.InitializeAsync().ConfigureAwait(false);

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

        /// <inheritdoc/>
        public override async ValueTask DisposeAsync()
        {
            try
            {
                if (!TestOk())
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

            // Closing the context (in the base) flushes the recorded video into
            // _dir, where the logger's directory scan finds and attaches it.
            await base.DisposeAsync().ConfigureAwait(false);
        }
    }
}
