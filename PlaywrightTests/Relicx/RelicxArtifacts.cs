using System;
using System.IO;
using System.Text;

namespace Relicx.PlaywrightSupport
{
    /// <summary>
    /// Naming convention that maps a test's display name to the on-disk artifact
    /// directory the Relicx report pipeline scans.
    /// <para/>
    /// The Relicx VSTest logger implements the <b>identical</b> <see cref="Slug"/>
    /// so the writer (this library, running inside the test) and the reader (the
    /// logger, running in the same test host) agree without sharing an assembly.
    /// If you change <see cref="Slug"/> here, change it in lockstep in
    /// <c>Relicx.TestLogger/AttachmentResolver.cs</c> — otherwise attachments stop
    /// matching their tests.
    /// </summary>
    public static class RelicxArtifacts
    {
        /// <summary>
        /// Output root (relative to the test working directory). Playwright's JS
        /// runner uses the same <c>test-results</c> convention, and both the logger
        /// and <c>playwright_artifacts.py</c> already scan it.
        /// </summary>
        public const string TestResultsRoot = "test-results";

        /// <summary>
        /// Env var the Relicx runner sets to the absolute <c>test-results</c> dir.
        /// A test host's working directory isn't guaranteed to be the project dir,
        /// so we can't rely on <see cref="Directory.GetCurrentDirectory"/> to put
        /// artifacts where the uploader/logger look — the runner tells us explicitly.
        /// </summary>
        public const string ResultsDirEnvVar = "RELICX_TEST_RESULTS_DIR";

        /// <summary>
        /// Absolute artifact directory for <paramref name="displayName"/>, created
        /// on demand. Pass this as <c>RecordVideoDir</c> and write the trace here.
        /// </summary>
        public static string DirectoryFor(string? displayName, string? baseDir = null)
        {
            var dir = Path.Combine(ResolveResultsRoot(baseDir), Slug(displayName));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static string ResolveResultsRoot(string? baseDir)
        {
            if (!string.IsNullOrEmpty(baseDir))
            {
                return Path.Combine(baseDir!, TestResultsRoot);
            }

            var env = Environment.GetEnvironmentVariable(ResultsDirEnvVar);
            if (!string.IsNullOrWhiteSpace(env))
            {
                return env!;
            }

            return Path.Combine(Directory.GetCurrentDirectory(), TestResultsRoot);
        }

        /// <summary>
        /// Deterministic, filesystem-safe id for a test's display name. Sanitizes to
        /// <c>[A-Za-z0-9._-]</c>, collapses runs of the replacement char, caps the
        /// readable portion, and appends an FNV-1a hash of the <i>full</i> name so
        /// two distinct-but-similar cases (e.g. long <c>[Theory]</c> rows) never
        /// collide onto the same directory.
        /// </summary>
        public static string Slug(string? displayName)
        {
            var name = displayName ?? string.Empty;
            var sb = new StringBuilder(name.Length + 9);
            var lastReplaced = false;
            foreach (var c in name)
            {
                var keep = (c >= 'A' && c <= 'Z')
                    || (c >= 'a' && c <= 'z')
                    || (c >= '0' && c <= '9')
                    || c == '.' || c == '-' || c == '_';
                if (keep)
                {
                    sb.Append(c);
                    lastReplaced = false;
                }
                else if (!lastReplaced)
                {
                    sb.Append('_');
                    lastReplaced = true;
                }
            }

            var cleaned = sb.ToString().Trim('_', '.', '-', ' ');
            if (cleaned.Length == 0)
            {
                cleaned = "test";
            }
            if (cleaned.Length > 100)
            {
                cleaned = cleaned.Substring(0, 100);
            }

            return cleaned + "-" + Fnv1a(name);
        }

        private static string Fnv1a(string s)
        {
            unchecked
            {
                const uint offset = 2166136261;
                const uint prime = 16777619;
                var hash = offset;
                foreach (var b in Encoding.UTF8.GetBytes(s))
                {
                    hash ^= b;
                    hash *= prime;
                }
                return hash.ToString("x8");
            }
        }
    }
}
