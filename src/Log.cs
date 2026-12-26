using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace SilksongHealthBar
{
    /// <summary>
    /// Appends to health-bar.log next to the mod, in the same format run.sh
    /// uses, so one file tells the whole story of a launch.
    ///
    /// This is the only diagnostic channel there is. The machine this mod was
    /// written for boots straight into Steam Big Picture inside gamescope, with
    /// no terminal in sight, so a failure that does not reach this file cannot
    /// be investigated at all. Every step of the boot chain logs a line.
    ///
    /// Nothing here may throw. A logger that takes the game down with it is
    /// worse than no logger.
    /// </summary>
    internal static class Log
    {
        private const long MaxBytes = 1024 * 1024;

        private static readonly object Gate = new object();
        private static string path;

        internal static void Init(string directory)
        {
            try
            {
                path = Path.Combine(directory, "health-bar.log");

                // run.sh trims the file on its way past, but a direct launch or
                // a long session can still let it grow.
                var info = new FileInfo(path);
                if (info.Exists && info.Length > MaxBytes)
                {
                    File.WriteAllText(path, string.Empty);
                }
            }
            catch
            {
                path = null;
            }
        }

        internal static void Info(string message) => Write("loader", message);

        internal static void Bars(string message) => Write("bars", message);

        internal static void Error(string message, Exception error)
        {
            Write("ERROR", error == null ? message : message + ": " + Describe(error));
        }

        private static string Describe(Exception error)
        {
            var text = new StringBuilder();
            for (var current = error; current != null; current = current.InnerException)
            {
                if (text.Length > 0)
                {
                    text.Append(" <- ");
                }

                text.Append(current.GetType().Name).Append(": ").Append(current.Message);
            }

            text.Append(" | ")
                .Append(
                    (error.StackTrace ?? string.Empty)
                        .Replace("\n", " / ", StringComparison.Ordinal)
                        .Trim()
                );
            return text.ToString();
        }

        private static void Write(string tag, string message)
        {
            if (path == null)
            {
                return;
            }

            try
            {
                var stamp = DateTime.UtcNow.ToString(
                    "yyyy-MM-dd'T'HH:mm:ss'Z'",
                    CultureInfo.InvariantCulture
                );
                var line = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} {1,-8} {2}\n",
                    stamp,
                    tag,
                    message
                );

                lock (Gate)
                {
                    File.AppendAllText(path, line);
                }
            }
            catch
            {
                // A log write failing must never disturb the game.
            }
        }
    }
}
