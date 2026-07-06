using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Relicx.PlaywrightSupport
{
    /// <summary>
    /// Handle returned by <see cref="RelicxCapture.BeginAsync"/>. Stops the trace
    /// (and, on failure, saves a screenshot) into the test's artifact directory
    /// when disposed. Every operation is best-effort and swallows its own errors so
    /// teardown of the customer's test is never disrupted.
    /// </summary>
    public sealed class RelicxCaptureSession : IAsyncDisposable
    {
        private readonly IBrowserContext? _context;
        private readonly string _dir;
        private readonly RelicxCaptureOptions _options;
        private int _screenshotSeq;
        private bool _stopped;

        internal RelicxCaptureSession(IBrowserContext? context, string dir, RelicxCaptureOptions options)
        {
            _context = context;
            _dir = dir;
            _options = options;
        }

        /// <summary>
        /// Save a full-page screenshot for <paramref name="page"/>. Call this from
        /// your <c>catch</c> block, where the page is still open.
        /// </summary>
        public async Task CaptureFailureAsync(IPage? page)
        {
            if (page == null || !_options.ScreenshotOnFailure)
            {
                return;
            }

            try
            {
                var name = _screenshotSeq == 0 ? "screenshot-failed.png" : $"screenshot-failed-{_screenshotSeq}.png";
                _screenshotSeq++;
                await page.ScreenshotAsync(new PageScreenshotOptions
                {
                    Path = Path.Combine(_dir, name),
                    FullPage = true,
                }).ConfigureAwait(false);
            }
            catch
            {
                // best-effort
            }
        }

        /// <summary>Stop the trace and flush it to <c>trace.zip</c>. Idempotent.</summary>
        public async Task StopAsync()
        {
            if (_stopped)
            {
                return;
            }
            _stopped = true;

            if (_options.Trace && _context != null)
            {
                try
                {
                    await _context.Tracing.StopAsync(new TracingStopOptions
                    {
                        Path = Path.Combine(_dir, "trace.zip"),
                    }).ConfigureAwait(false);
                }
                catch
                {
                    // best-effort
                }
            }
        }

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            await StopAsync().ConfigureAwait(false);
        }
    }
}
