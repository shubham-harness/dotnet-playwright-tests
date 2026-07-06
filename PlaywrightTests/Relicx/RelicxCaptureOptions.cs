namespace Relicx.PlaywrightSupport
{
    /// <summary>
    /// Capture toggles for <see cref="RelicxCapture"/> / <c>RelicxPageTest</c>.
    /// Defaults mirror the JS runner's forced <c>trace:'on'</c> so C# gets the
    /// same "everything captured" behaviour without per-test tuning.
    /// </summary>
    public sealed class RelicxCaptureOptions
    {
        /// <summary>Start a Playwright trace for the test (drives the Trace Viewer).</summary>
        public bool Trace { get; set; } = true;

        /// <summary>Record per-action screenshots into the trace.</summary>
        public bool Screenshots { get; set; } = true;

        /// <summary>Record DOM snapshots into the trace.</summary>
        public bool Snapshots { get; set; } = true;

        /// <summary>Embed test sources into the trace.</summary>
        public bool Sources { get; set; } = true;

        /// <summary>Save a standalone full-page screenshot when the test fails.</summary>
        public bool ScreenshotOnFailure { get; set; } = true;
    }
}
