using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Relicx.PlaywrightSupport
{
    /// <summary>
    /// Framework-agnostic Playwright capture for suites that create their own
    /// <see cref="IBrowserContext"/> (custom fixtures, helpers, page-object
    /// factories) rather than deriving from a Playwright <c>PageTest</c> base class.
    /// <para/>
    /// Usage (one line each at the two seams you already control):
    /// <code>
    /// // when building context options — routes the video into the scanned dir:
    /// options.RecordVideoDir = RelicxCapture.VideoDir(displayName);
    ///
    /// // right after creating the context:
    /// await using var capture = await RelicxCapture.BeginAsync(context, displayName);
    /// try { /* run test with page */ }
    /// catch { await capture.CaptureFailureAsync(page); throw; }
    /// </code>
    /// Pass the test's <b>display name</b> (e.g. <c>TestContext.Current.Test.TestDisplayName</c>
    /// on xUnit v3, <c>TestContext.CurrentContext.Test.Name</c> on NUnit,
    /// <c>TestContext.TestName</c> on MSTest) so each case — including data-driven
    /// <c>[Theory]</c> rows — gets its own artifacts that match up in the report.
    /// </summary>
    public static class RelicxCapture
    {
        /// <summary>Directory to hand to <c>RecordVideoDir</c> for <paramref name="testDisplayName"/>.</summary>
        public static string VideoDir(string testDisplayName)
        {
            return RelicxArtifacts.DirectoryFor(testDisplayName);
        }

        /// <summary>
        /// Start capture for <paramref name="context"/> and return a session to
        /// dispose at the end of the test. Never throws — a broken capture must not
        /// fail the customer's test.
        /// </summary>
        public static async Task<RelicxCaptureSession> BeginAsync(
            IBrowserContext context,
            string testDisplayName,
            RelicxCaptureOptions? options = null)
        {
            options = options ?? new RelicxCaptureOptions();
            var dir = RelicxArtifacts.DirectoryFor(testDisplayName);

            if (options.Trace && context != null)
            {
                try
                {
                    await context.Tracing.StartAsync(new TracingStartOptions
                    {
                        Screenshots = options.Screenshots,
                        Snapshots = options.Snapshots,
                        Sources = options.Sources,
                        Title = testDisplayName,
                    }).ConfigureAwait(false);
                }
                catch
                {
                    // Best-effort: capture is a debugging aid, never a gate.
                }
            }

            return new RelicxCaptureSession(context, dir, options);
        }
    }
}
